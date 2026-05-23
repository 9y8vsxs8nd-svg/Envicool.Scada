using Envicool.Scada.Core.Mes;
using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Application.Services.Mes;

/// <summary>
/// MES 过站状态机：扫码 → 工站检查 → 测试(OK/NG/超时) → 上传测试数据 → 过站。
/// 过程采集在 SQLite 实时表；本服务仅在测试结束时经 API 向 MES 提交「最终一次」结果，
/// 由 MES 服务端写入 SQL Server。上传成功后才允许过站。
/// </summary>
public sealed class MesWorkflowService : IMesWorkflowService, IDisposable
{
    private readonly IProjectStore _projectStore;
    private readonly ITagService _tagService;
    private readonly IMesRuntimeContext _runtime;
    private readonly MesApiClient _api;
    private readonly ITestRecordStore _testRecordStore;
    private readonly IScadaTraceLog _trace;
    private readonly IScadaTraceContext _traceContext;
    private readonly ILogger<MesWorkflowService> _logger;
    private readonly object _sync = new();

    private MesWorkflowState _state = MesWorkflowState.Idle;
    private string _statusMessage = "等待扫描条码";
    private Timer? _testTimeoutTimer;
    private int _testTimeoutRunning;
    private int _testCountdownRemaining;
    private int _testTimeoutTotalSeconds;
    private PendingPassSession? _pendingPass;

    private sealed record PendingPassSession(
        TestOutcome Outcome,
        string UploadPayloadJson,
        string PassPayloadJson);

    public MesWorkflowService(
        IProjectStore projectStore,
        ITagService tagService,
        IMesRuntimeContext runtime,
        MesApiClient api,
        ITestRecordStore testRecordStore,
        IScadaTraceLog trace,
        IScadaTraceContext traceContext,
        ILogger<MesWorkflowService> logger)
    {
        _projectStore = projectStore;
        _tagService = tagService;
        _runtime = runtime;
        _api = api;
        _testRecordStore = testRecordStore;
        _trace = trace;
        _traceContext = traceContext;
        _logger = logger;
    }

    public MesWorkflowState State => _state;

    public string StatusMessage => _statusMessage;

    public string? CurrentBarcode => _runtime.Barcode;

    public bool CanScanBarcode => MesWorkflowRules.CanAcceptNewBarcode(_state);

    public bool CanRetryPassStation => _state == MesWorkflowState.PassFailed && _pendingPass is not null;

    public bool CanForcePassStation => CanRetryPassStation;

    public int TestCountdownSeconds => _testCountdownRemaining;

    public int TestTimeoutTotalSeconds => _testTimeoutTotalSeconds;

    public event EventHandler? Changed;

    public async Task<bool> ScanBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (MesWorkflowRules.IsWorkflowBusy(_state))
            {
                _trace.Operation(
                    "ScanBarcodeBlocked",
                    false,
                    message: $"state={_state}",
                    barcode: _runtime.Barcode,
                    stationCode: _runtime.ResolvedStationCode);
                _logger.LogWarning(
                    "MES scan blocked: state={State}, barcode={Barcode}",
                    _state,
                    _runtime.Barcode);
                return false;
            }
        }

        var project = await EnsureProjectAsync(cancellationToken);
        if (project is null)
            return false;

        if (!project.Mes.Enabled)
        {
            SetState(MesWorkflowState.Error, "MES 对接未启用");
            return false;
        }

        barcode = barcode.Trim();
        if (string.IsNullOrWhiteSpace(barcode))
        {
            SetState(MesWorkflowState.Error, "条码不能为空");
            return false;
        }

        lock (_sync)
        {
            if (!MesWorkflowRules.CanAcceptNewBarcode(_state))
                return false;

            _state = MesWorkflowState.CheckingStation;
            _statusMessage = "正在检查工站…";
        }

        NotifyChanged();

        CancelTestTimeout();
        _pendingPass = null;
        _traceContext.SessionId = Guid.NewGuid().ToString("N")[..12];
        _traceContext.ApplyProject(
            project.Mes.OperatorId,
            project.Mes.EquipmentNo,
            project.MachineId);
        _runtime.Barcode = barcode;
        _runtime.ApplyProject(project);
        _trace.Operation(
            "ScanBarcode",
            true,
            message: "条码已录入",
            barcode,
            _runtime.ResolvedStationCode,
            sessionId: _traceContext.SessionId);

        if (string.IsNullOrWhiteSpace(_runtime.ResolvedStationCode))
        {
            SetState(MesWorkflowState.Error, "工位编码未配置");
            return false;
        }

        var checkUrl = MesUrlResolver.Resolve(project.Mes.StationCheckUrl, project, _runtime);
        var checkPayload = MesStandardPayloadBuilder.BuildStationCheck(project, _runtime);

        var (checkOk, checkMsg) = await _api.PostJsonAsync(checkUrl, project.Mes, checkPayload, cancellationToken);

        if (!checkOk)
        {
            _trace.Operation(
                "StationCheck",
                false,
                message: checkMsg,
                barcode,
                _runtime.ResolvedStationCode,
                sessionId: _traceContext.SessionId);
            SetState(MesWorkflowState.Error, $"工站检查失败: {checkMsg}");
            return false;
        }

        _trace.Operation(
            "StationCheck",
            true,
            message: checkMsg,
            barcode,
            _runtime.ResolvedStationCode,
            sessionId: _traceContext.SessionId);
        EnterTestingAfterStationOk(project);
        return true;
    }

    public async Task<bool> CompleteTestAsync(
        TestOutcome outcome,
        CancellationToken cancellationToken = default)
    {
        if (_state != MesWorkflowState.Testing && outcome != TestOutcome.Timeout)
        {
            SetState(MesWorkflowState.Error, "当前不在测试阶段，请先扫描条码");
            return false;
        }

        if (Interlocked.CompareExchange(ref _testTimeoutRunning, 1, 0) != 0
            && outcome == TestOutcome.Timeout)
            return false;

        try
        {
            CancelTestTimeout();

            var project = _projectStore.Current;
            if (project is null || !project.Mes.Enabled)
            {
                SetState(MesWorkflowState.Error, "MES 未就绪");
                return false;
            }

            if (string.IsNullOrWhiteSpace(_runtime.Barcode))
            {
                SetState(MesWorkflowState.Error, "条码丢失，请重新扫描");
                return false;
            }

            var resultLabel = MapResult(outcome);
            _trace.Operation(
                outcome == TestOutcome.Timeout ? "TestTimeout" : "TestComplete",
                true,
                message: $"操作员确认 {resultLabel}",
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                result: resultLabel,
                sessionId: _traceContext.SessionId);
            SetState(
                MesWorkflowState.Uploading,
                outcome == TestOutcome.Timeout
                    ? "步骤1/2：上传测试数据（超时异常）…"
                    : $"步骤1/2：上传测试数据（{resultLabel}）…");

            // —— 步骤 1：必须先上传，MES 成功后才允许过站 ——
            var uploadOk = await UploadTestDataAsync(project, outcome, cancellationToken);
            if (!uploadOk)
                return false;

            // —— 步骤 2：仅在上传成功后，且 OK + 自动过站 ——
            if (outcome == TestOutcome.Ok && project.Mes.AutoPassStation)
            {
                var passOk = await ExecutePassStationAsync(
                    project,
                    outcome,
                    forcePass: false,
                    forceReason: null,
                    cancellationToken);

                if (!passOk)
                    return false;

                SetState(MesWorkflowState.Completed, "上传成功 → 自动过站成功");
                ResetBarcode();
                _pendingPass = null;
                return true;
            }

            var suffix = outcome == TestOutcome.Ok && !project.Mes.AutoPassStation
                ? "（未启用自动过站）"
                : string.Empty;
            SetState(MesWorkflowState.Completed, $"测试数据已上传{suffix}");
            ResetBarcode();
            _pendingPass = null;
            return true;
        }
        finally
        {
            Interlocked.Exchange(ref _testTimeoutRunning, 0);
        }
    }

    public async Task<bool> RetryPassStationAsync(CancellationToken cancellationToken = default)
    {
        var project = _projectStore.Current;
        if (project is null || !CanRetryPassStation)
            return false;

        var ok = await ExecutePassStationAsync(
            project,
            _pendingPass!.Outcome,
            forcePass: false,
            forceReason: null,
            cancellationToken);

        if (ok)
        {
            _trace.Operation(
                "PassStationRetry",
                true,
                message: "重试过站成功",
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                result: "OK",
                sessionId: _traceContext.SessionId);
            FinishAfterPassSuccess(forcePass: false);
        }
        else
        {
            _trace.Operation(
                "PassStationRetry",
                false,
                message: StatusMessage,
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                sessionId: _traceContext.SessionId);
        }

        return ok;
    }

    public async Task<bool> ForcePassStationAsync(
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var project = _projectStore.Current;
        if (project is null || !CanForcePassStation)
            return false;

        var ok = await ExecutePassStationAsync(
            project,
            _pendingPass!.Outcome,
            forcePass: true,
            forceReason: reason ?? "现场强制过站",
            cancellationToken);

        if (ok)
        {
            _trace.Operation(
                "PassStationForce",
                true,
                message: reason ?? "现场强制过站",
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                result: "OK",
                extra: new Dictionary<string, string> { ["forcePass"] = "true" },
                sessionId: _traceContext.SessionId);
            FinishAfterPassSuccess(forcePass: true);
        }
        else
        {
            _trace.Operation(
                "PassStationForce",
                false,
                message: StatusMessage,
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                sessionId: _traceContext.SessionId);
        }

        return ok;
    }

    public void Reset()
    {
        _trace.Operation(
            "WorkflowReset",
            true,
            message: "流程已重置",
            barcode: _runtime.Barcode,
            stationCode: _runtime.ResolvedStationCode,
            sessionId: _traceContext.SessionId);
        CancelTestTimeout();
        ResetBarcode();
        _pendingPass = null;
        _traceContext.SessionId = null;
        SetState(MesWorkflowState.Idle, "等待扫描条码");
    }

    public void Dispose() => CancelTestTimeout();

    private void EnterTestingAfterStationOk(ScadaProject project)
    {
        var timeoutSec = Math.Clamp(project.Mes.TestTimeoutSeconds, 10, 3600);
        StartTestTimeout(timeoutSec);
        _trace.Operation(
            "TestStart",
            true,
            message: $"进入测试，超时 {timeoutSec}s",
            barcode: _runtime.Barcode,
            stationCode: _runtime.ResolvedStationCode,
            sessionId: _traceContext.SessionId);
        SetState(
            MesWorkflowState.Testing,
            $"工站检查通过，请测试（超时 {timeoutSec}s）");
    }

    /// <summary>步骤1：向 MES 提交本条码最终测试数据（单次）；成功返回 true。</summary>
    private async Task<bool> UploadTestDataAsync(
        ScadaProject project,
        TestOutcome outcome,
        CancellationToken cancellationToken)
    {
        var tags = _tagService.Tags.ToList();
        var uploadJson = MesStandardPayloadBuilder.BuildTestUpload(outcome, tags, project, _runtime);
        var uploadUrl = MesUrlResolver.Resolve(project.Mes.TestUploadUrl, project, _runtime);

        var (ok, msg) = await _api.PostJsonAsync(uploadUrl, project.Mes, uploadJson, cancellationToken);

        if (ok)
        {
            _trace.Operation(
                "TestDataUpload",
                true,
                message: "MES 上传成功",
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                result: MapResult(outcome),
                sessionId: _traceContext.SessionId);
            _logger.LogInformation(
                "MES upload OK before pass. barcode={Barcode}, result={Result}",
                _runtime.Barcode,
                MapResult(outcome));

            if (outcome == TestOutcome.Ok && project.Mes.AutoPassStation)
            {
                _pendingPass = new PendingPassSession(
                    outcome,
                    uploadJson,
                    MesStandardPayloadBuilder.BuildPassStation(outcome, project, _runtime));
            }

            if (!(outcome == TestOutcome.Ok && project.Mes.AutoPassStation))
            {
                await SaveTestRecordAsync(
                    project,
                    outcome,
                    uploadJson,
                    uploadSuccess: true,
                    passSuccess: false,
                    cancellationToken);
            }

            return true;
        }

        _trace.Operation(
            "TestDataUpload",
            false,
            message: msg,
            barcode: _runtime.Barcode,
            stationCode: _runtime.ResolvedStationCode,
            result: MapResult(outcome),
            sessionId: _traceContext.SessionId);
        SetState(MesWorkflowState.Error, $"测试结果上传失败（未过站）: {msg}");
        return false;
    }

    /// <summary>步骤2：仅在上传已成功之后调用过站接口。</summary>
    private async Task<bool> ExecutePassStationAsync(
        ScadaProject project,
        TestOutcome outcome,
        bool forcePass,
        string? forceReason,
        CancellationToken cancellationToken)
    {
        if (_pendingPass is null && !forcePass)
        {
            SetState(MesWorkflowState.Error, "无待过站会话，请先完成数据上传");
            return false;
        }

        SetState(
            MesWorkflowState.PassingStation,
            forcePass ? "步骤2/2：强制过站（应急）…" : "步骤2/2：上传已成功，正在自动过站…");

        var passJson = forcePass
            ? MesStandardPayloadBuilder.BuildPassStation(outcome, project, _runtime, true, forceReason)
            : _pendingPass!.PassPayloadJson;

        var passUrl = MesUrlResolver.Resolve(project.Mes.PassStationUrl, project, _runtime);
        var (passOk, passMsg) = await _api.PostJsonAsync(passUrl, project.Mes, passJson, cancellationToken);

        if (passOk)
        {
            _trace.Operation(
                "PassStation",
                true,
                message: forcePass ? "强制过站成功" : "自动过站成功",
                barcode: _runtime.Barcode,
                stationCode: _runtime.ResolvedStationCode,
                result: "OK",
                sessionId: _traceContext.SessionId);

            if (_pendingPass is not null)
            {
                await SaveTestRecordAsync(
                    project,
                    outcome,
                    _pendingPass.UploadPayloadJson,
                    uploadSuccess: true,
                    passSuccess: true,
                    cancellationToken);
            }

            _pendingPass = null;
            return true;
        }

        _trace.Operation(
            "PassStation",
            false,
            message: passMsg,
            barcode: _runtime.Barcode,
            stationCode: _runtime.ResolvedStationCode,
            result: MapResult(outcome),
            sessionId: _traceContext.SessionId);
        _pendingPass ??= new PendingPassSession(
            outcome,
            string.Empty,
            passJson);

        SetState(
            MesWorkflowState.PassFailed,
            $"上传已成功，自动过站失败: {passMsg}。可【重试过站】或【强制过站】");
        return false;
    }

    private void StartTestTimeout(int timeoutSeconds)
    {
        CancelTestTimeout();
        _testCountdownRemaining = timeoutSeconds;
        _testTimeoutTotalSeconds = timeoutSeconds;
        NotifyChanged();

        _testTimeoutTimer = new Timer(OnTestCountdownTick, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    private void OnTestCountdownTick(object? state)
    {
        int remaining;
        bool shouldTimeout;
        lock (_sync)
        {
            if (_state != MesWorkflowState.Testing)
            {
                CancelTestTimeout();
                return;
            }

            _testCountdownRemaining = Math.Max(0, _testCountdownRemaining - 1);
            remaining = _testCountdownRemaining;
            shouldTimeout = remaining <= 0;
            if (shouldTimeout)
                CancelTestTimeout();
        }

        NotifyChanged();

        if (shouldTimeout)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await CompleteTestAsync(TestOutcome.Timeout);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "MES test timeout handler failed.");
                }
            });
        }
    }

    private void CancelTestTimeout()
    {
        _testTimeoutTimer?.Dispose();
        _testTimeoutTimer = null;
        _testCountdownRemaining = 0;
    }

    private void FinishAfterPassSuccess(bool forcePass)
    {
        SetState(
            MesWorkflowState.Completed,
            forcePass ? "上传已成功 → 强制过站完成" : "上传已成功 → 重试过站成功");
        ResetBarcode();
        _pendingPass = null;
    }

    private void ResetBarcode() => _runtime.Barcode = null;

    private async Task<ScadaProject?> EnsureProjectAsync(CancellationToken cancellationToken)
    {
        if (_projectStore.Current is not null)
            return _projectStore.Current;

        try
        {
            return await _projectStore.LoadAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load project for MES workflow.");
            SetState(MesWorkflowState.Error, "工程加载失败");
            return null;
        }
    }

    private async Task SaveTestRecordAsync(
        ScadaProject project,
        TestOutcome outcome,
        string payloadJson,
        bool uploadSuccess,
        bool passSuccess,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_runtime.Barcode))
            return;

        try
        {
            await _testRecordStore.SaveAsync(
                new TestRecordSaveRequest
                {
                    SessionId = _traceContext.SessionId ?? Guid.NewGuid().ToString("N"),
                    Barcode = _runtime.Barcode!,
                    StationCode = _runtime.ResolvedStationCode ?? project.Mes.StationCode,
                    EquipmentNo = project.Mes.EquipmentNo,
                    Operator = project.Mes.OperatorId,
                    Result = MapResult(outcome),
                    DefectCode = null,
                    UploadSuccess = uploadSuccess,
                    PassSuccess = passSuccess,
                    OfflineCached = false,
                    PayloadJson = payloadJson,
                    TestTimeUtc = DateTime.UtcNow
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save test record to SQLite.");
        }
    }

    private static string MapResult(TestOutcome outcome) =>
        outcome switch
        {
            TestOutcome.Ok => "OK",
            TestOutcome.Ng => "NG",
            TestOutcome.Timeout => "TIMEOUT",
            _ => "NG"
        };

    private void SetState(MesWorkflowState state, string message)
    {
        lock (_sync)
        {
            _state = state;
            _statusMessage = message;
        }

        NotifyChanged();
    }

    private void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
