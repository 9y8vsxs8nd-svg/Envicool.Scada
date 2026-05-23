using System.Collections.ObjectModel;
using System.Windows.Threading;
using Envicool.Scada.Application.Services;
using Envicool.Scada.Application.Services.Mes;
using Envicool.Scada.Core;
using Envicool.Scada.Core.Engine;
using Envicool.Scada.Core.Mes;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace Envicool.Scada.App.ViewModels;

/// <summary>
/// 设备通讯连接/断开（底层 ScadaEngine）、展示实时点位/MES 状态、扫码与 OK/NG 调用 MesWorkflowService。
/// </summary>
public sealed class MonitorViewModel : BindableBase, INavigationAware
{
    private readonly ITagService _tagService;
    private readonly IScadaEngine _scadaEngine;
    private readonly IMesWorkflowService _mesWorkflow;
    private readonly IProjectStore _projectStore;
    private readonly DispatcherTimer _monitorRefreshTimer;

    private string _headerLine = "-";
    private string _headerWorkOrder = "-";
    private string _headerStation = "-";
    private string _headerProduct = "-";
    private string _headerOperator = "-";
    private string _headerEquipment = "-";
    private string _testTimeoutDisplay = "-";
    private string _overallTestResultText = "待测试";
    private bool _isOverallResultOk;
    private bool _isOverallResultNg;
    private bool _isOverallResultPending = true;

    private bool _isDeviceConnected;
    private string _deviceConnectionStatus = "已断开";

    private string _barcodeInput = string.Empty;
    private string _currentUnitBarcode = "-";
    private string _mesStateDisplay = "空闲";
    private bool _canScanBarcode = true;

    private string _testCountdownText = "--";
    private bool _isTestCountdownActive;
    private string _systemLogText = string.Empty;
    private string? _activeUnitBarcode;
    private MesWorkflowState _previousMesState = MesWorkflowState.Idle;
    private bool _isBarcodeScanInProgress;
    private bool _isSystemLogVisible = true;

    public MonitorViewModel(
        ITagService tagService,
        IScadaEngine scadaEngine,
        IMesWorkflowService mesWorkflow,
        IProjectStore projectStore)
    {
        _tagService = tagService;
        _scadaEngine = scadaEngine;
        _mesWorkflow = mesWorkflow;
        _projectStore = projectStore;

        TestItems = new ObservableCollection<MonitorTestItemRow>();
        TestHistory = new ObservableCollection<MonitorHistoryRow>();

        ConnectDeviceCommand = new DelegateCommand(
            async () => await ConnectDeviceAsync(),
            () => !_scadaEngine.IsRunning);
        DisconnectDeviceCommand = new DelegateCommand(
            async () => await DisconnectDeviceAsync(),
            () => _scadaEngine.IsRunning);

        ScanBarcodeCommand = new DelegateCommand(
            async () => await ScanBarcodeAsync(),
            () => CanScanBarcode);

        _mesWorkflow.Changed += OnMesWorkflowChanged;

        _monitorRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _monitorRefreshTimer.Tick += (_, _) => RefreshMonitorData();
        UpdateProjectHeader();
        UpdateOverallTestResult("等待");
        UpdateMesWorkflowUi();
        AppendSystemLog("工位监视已就绪");
    }

    public ObservableCollection<MonitorTestItemRow> TestItems { get; }
    public ObservableCollection<MonitorHistoryRow> TestHistory { get; }

    public string HeaderLine
    {
        get => _headerLine;
        private set => SetProperty(ref _headerLine, value);
    }

    public string HeaderWorkOrder
    {
        get => _headerWorkOrder;
        private set => SetProperty(ref _headerWorkOrder, value);
    }

    public string HeaderStation
    {
        get => _headerStation;
        private set => SetProperty(ref _headerStation, value);
    }

    public string HeaderProduct
    {
        get => _headerProduct;
        private set => SetProperty(ref _headerProduct, value);
    }

    public string HeaderOperator
    {
        get => _headerOperator;
        private set => SetProperty(ref _headerOperator, value);
    }

    public string HeaderEquipment
    {
        get => _headerEquipment;
        private set => SetProperty(ref _headerEquipment, value);
    }

    public string TestTimeoutDisplay
    {
        get => _testTimeoutDisplay;
        private set => SetProperty(ref _testTimeoutDisplay, value);
    }

    public string OverallTestResultText
    {
        get => _overallTestResultText;
        private set => SetProperty(ref _overallTestResultText, value);
    }

    public bool IsOverallResultOk
    {
        get => _isOverallResultOk;
        private set => SetProperty(ref _isOverallResultOk, value);
    }

    public bool IsOverallResultNg
    {
        get => _isOverallResultNg;
        private set => SetProperty(ref _isOverallResultNg, value);
    }

    public bool IsOverallResultPending
    {
        get => _isOverallResultPending;
        private set => SetProperty(ref _isOverallResultPending, value);
    }

    public bool IsDeviceConnected
    {
        get => _isDeviceConnected;
        private set => SetProperty(ref _isDeviceConnected, value);
    }

    public string DeviceConnectionStatus
    {
        get => _deviceConnectionStatus;
        private set => SetProperty(ref _deviceConnectionStatus, value);
    }

    public string BarcodeInput
    {
        get => _barcodeInput;
        set
        {
            if (value is null)
            {
                SetProperty(ref _barcodeInput, string.Empty);
                return;
            }

            if (value.IndexOfAny(['\r', '\n']) >= 0)
            {
                var code = ExtractBarcodeBeforeTerminator(value);
                SetProperty(ref _barcodeInput, code);
                _ = ScanBarcodeAsync();
                return;
            }

            SetProperty(ref _barcodeInput, value);
        }
    }

    public string CurrentUnitBarcode
    {
        get => _currentUnitBarcode;
        private set => SetProperty(ref _currentUnitBarcode, value);
    }

    public string MesStateDisplay
    {
        get => _mesStateDisplay;
        private set => SetProperty(ref _mesStateDisplay, value);
    }

    public bool CanScanBarcode
    {
        get => _canScanBarcode;
        private set => SetProperty(ref _canScanBarcode, value);
    }

    public string TestCountdownText
    {
        get => _testCountdownText;
        private set => SetProperty(ref _testCountdownText, value);
    }

    public bool IsTestCountdownActive
    {
        get => _isTestCountdownActive;
        private set => SetProperty(ref _isTestCountdownActive, value);
    }

    public string SystemLogText
    {
        get => _systemLogText;
        private set => SetProperty(ref _systemLogText, value);
    }

    public bool IsSystemLogVisible
    {
        get => _isSystemLogVisible;
        set => SetProperty(ref _isSystemLogVisible, value);
    }

    public DelegateCommand ConnectDeviceCommand { get; }
    public DelegateCommand DisconnectDeviceCommand { get; }
    public DelegateCommand ScanBarcodeCommand { get; }

    public bool IsNavigationTarget(NavigationContext navigationContext) => true;

    public void OnNavigatedFrom(NavigationContext navigationContext) =>
        _monitorRefreshTimer.Stop();

    public async void OnNavigatedTo(NavigationContext navigationContext)
    {
        _monitorRefreshTimer.Start();
        UpdateProjectHeader();

        if (!_scadaEngine.IsRunning)
            await ConnectDeviceAsync();

        UpdateMesWorkflowUi();
        RefreshMonitorData();
    }

    private async Task ScanBarcodeAsync()
    {
        if (_isBarcodeScanInProgress)
            return;

        var barcode = ExtractBarcodeBeforeTerminator(BarcodeInput);
        if (string.IsNullOrWhiteSpace(barcode))
            return;

        if (!_mesWorkflow.CanScanBarcode)
        {
            AppendSystemLog(FormatScanBlockedMessage());
            return;
        }

        _isBarcodeScanInProgress = true;
        try
        {
            if (!string.Equals(BarcodeInput, barcode, StringComparison.Ordinal))
                BarcodeInput = barcode;

            var ok = await _mesWorkflow.ScanBarcodeAsync(barcode);
            if (ok)
            {
                BarcodeInput = string.Empty;
                _activeUnitBarcode = _mesWorkflow.CurrentBarcode;
                UpdateOverallTestResult("测试中");
                AppendSystemLog($"已确认条码: {_activeUnitBarcode}");
            }
            else if (!_mesWorkflow.CanScanBarcode)
            {
                AppendSystemLog(FormatScanBlockedMessage());
            }
            else
                UpdateMesWorkflowUi();
        }
        finally
        {
            _isBarcodeScanInProgress = false;
        }
    }

    private static string ExtractBarcodeBeforeTerminator(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var index = text.IndexOfAny(['\r', '\n']);
        return (index >= 0 ? text[..index] : text).Trim();
    }

    private string FormatScanBlockedMessage()
    {
        var current = _mesWorkflow.CurrentBarcode;
        var baseText = _mesWorkflow.StatusMessage;
        return string.IsNullOrWhiteSpace(current)
            ? $"【防呆】当前测试未完成，请勿二次扫码。{baseText}"
            : $"【防呆】当前测试未完成（条码: {current}），请等待本件测试结束后再扫下一件。";
    }

    private void OnMesWorkflowChanged(object? sender, EventArgs e)
    {
        var state = _mesWorkflow.State;

        if (state == MesWorkflowState.Idle
            && _mesWorkflow.StatusMessage.StartsWith("等待扫描条码", StringComparison.Ordinal)
            && ShouldSyncWorkflowReset())
            ApplyWorkflowResetUi();

        if (state == MesWorkflowState.Completed
            && _previousMesState != MesWorkflowState.Completed
            && !string.IsNullOrWhiteSpace(_activeUnitBarcode))
        {
            var result = ResolveUnitTestResult(_mesWorkflow.StatusMessage);
            AddPassHistoryRow(_activeUnitBarcode, FormatHistoryResult(result), DateTime.Now);
            UpdateOverallTestResult(result);
            _activeUnitBarcode = null;
        }

        _previousMesState = state;

        UpdateMesWorkflowUi();

        if (!string.IsNullOrWhiteSpace(_mesWorkflow.StatusMessage))
            AppendSystemLog(_mesWorkflow.StatusMessage);
    }

    private bool ShouldSyncWorkflowReset() =>
        _previousMesState != MesWorkflowState.Idle
        || _activeUnitBarcode != null
        || !string.IsNullOrWhiteSpace(BarcodeInput)
        || _isBarcodeScanInProgress
        || !IsOverallResultPending;

    private void ApplyWorkflowResetUi()
    {
        BarcodeInput = string.Empty;
        _activeUnitBarcode = null;
        _previousMesState = MesWorkflowState.Idle;
        _isBarcodeScanInProgress = false;
        UpdateOverallTestResult("等待");
        UpdateMesWorkflowUi();
        AppendSystemLog("已复位：流程、条码与测试状态已清空");
    }

    private void UpdateMesWorkflowUi()
    {
        MesStateDisplay = FormatMesStateDisplay(_mesWorkflow.State);
        CurrentUnitBarcode = string.IsNullOrWhiteSpace(_mesWorkflow.CurrentBarcode)
            ? "-"
            : _mesWorkflow.CurrentBarcode!;

        CanScanBarcode = _mesWorkflow.CanScanBarcode;

        IsTestCountdownActive = _mesWorkflow.State == MesWorkflowState.Testing;
        if (IsTestCountdownActive)
            UpdateOverallTestResult("测试中");

        TestCountdownText = IsTestCountdownActive
            ? $"{_mesWorkflow.TestCountdownSeconds} S"
            : "--";

        ScanBarcodeCommand.RaiseCanExecuteChanged();
    }

    private static string? ResolveUnitTestResult(string statusMessage)
    {
        if (statusMessage.Contains("超时", StringComparison.OrdinalIgnoreCase)
            || statusMessage.Contains("TIMEOUT", StringComparison.OrdinalIgnoreCase))
            return "TIMEOUT";

        if (statusMessage.Contains("失败", StringComparison.OrdinalIgnoreCase)
            || statusMessage.Contains("不良", StringComparison.OrdinalIgnoreCase)
            || statusMessage.Contains("NG", StringComparison.OrdinalIgnoreCase))
            return "NG";

        if (statusMessage.Contains("成功", StringComparison.OrdinalIgnoreCase))
            return "OK";

        return null;
    }

    private static string FormatHistoryResult(string? result) =>
        result switch
        {
            "OK" => "OK",
            "NG" => "NG",
            "TIMEOUT" => "超时",
            _ => result ?? "完成"
        };

    private void RefreshMonitorData()
    {
        UpdateDeviceConnectionState();
        UpdateTestItemRows();
    }

    private void UpdateProjectHeader()
    {
        var project = _projectStore.Current;
        if (project is null)
        {
            _ = _projectStore.LoadAsync();
            project = _projectStore.Current;
        }

        if (project is null)
            return;

        var station = string.IsNullOrWhiteSpace(project.Mes.StationCode)
            ? "-"
            : project.Mes.StationCode;

        var equipment = string.IsNullOrWhiteSpace(project.Mes.EquipmentNo)
            ? "-"
            : project.Mes.EquipmentNo;

        var modelName = project.ProductModels.FirstOrDefault(m =>
                string.Equals(m.Id, project.ActiveProductModelId, StringComparison.OrdinalIgnoreCase))
            ?.Name
            ?? (project.ProductModels.Count > 0 ? project.ProductModels[0].Name : project.Name);

        HeaderLine = project.Name;
        HeaderWorkOrder = "-";
        HeaderStation = station;
        HeaderProduct = modelName;
        HeaderOperator = string.IsNullOrWhiteSpace(project.Mes.OperatorId) ? "-" : project.Mes.OperatorId;
        HeaderEquipment = equipment;
        UpdateTestTimeoutDisplay();
    }

    private void UpdateTestTimeoutDisplay()
    {
        var project = _projectStore.Current;
        var configured = project?.Mes.TestTimeoutSeconds is > 0 and var timeoutSec
            ? timeoutSec
            : 60;

        TestTimeoutDisplay = $"{configured} s";
    }

    private void UpdateDeviceConnectionState()
    {
        IsDeviceConnected = _scadaEngine.IsRunning;
        DeviceConnectionStatus = IsDeviceConnected ? "已连接" : "已断开";
    }

    private void UpdateTestItemRows()
    {
        var project = _projectStore.Current;
        var tags = _tagService.Tags.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

        var activeModel = project?.ProductModels.FirstOrDefault(m =>
            string.Equals(m.Id, project.ActiveProductModelId, StringComparison.OrdinalIgnoreCase));

        IEnumerable<MonitorTestItemRow> rows;

        if (activeModel is { Parameters.Count: > 0 })
        {
            rows = activeModel.Parameters.Select(p =>
            {
                tags.TryGetValue(p.LinkedTagId, out var tag);
                var numeric = TryParseNumeric(tag?.Value);
                return new MonitorTestItemRow
                {
                    TestItem = p.Name,
                    MeasuredValue = FormatValue(tag?.Value),
                    Unit = string.IsNullOrWhiteSpace(p.Unit) ? (tag?.DataType.ToString() ?? "-") : p.Unit,
                    Result = EvaluateItemResult(tag, numeric, p)
                };
            });
        }
        else
        {
            var testTags = tags.Values
                .Where(t => t.UploadEnabled)
                .OrderBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (project is not null && !project.Mes.UploadTestData)
            {
                testTags = testTags
                    .Where(t => !t.Id.StartsWith("test.", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            rows = testTags.Select(t => new MonitorTestItemRow
            {
                TestItem = string.IsNullOrWhiteSpace(t.Name) ? t.Id : t.Name,
                MeasuredValue = FormatValue(t.Value),
                Unit = t.DataType.ToString(),
                Result = MapQuality(t.Quality)
            });
        }

        ReplaceCollection(TestItems, rows);
    }

    private static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
            target.Add(item);
    }

    private void AddPassHistoryRow(string barcode, string result, DateTime time)
    {
        TestHistory.Insert(0, new MonitorHistoryRow
        {
            ProductCode = barcode,
            TestResult = result,
            Time = time.ToString("HH:mm:ss")
        });

        while (TestHistory.Count > 30)
            TestHistory.RemoveAt(TestHistory.Count - 1);
    }

    private void AppendSystemLog(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        var line = $"[{DateTime.Now:MM-dd HH:mm:ss}] {message.Trim()}";
        SystemLogText = string.IsNullOrEmpty(SystemLogText)
            ? line
            : line + Environment.NewLine + SystemLogText;

        var lines = SystemLogText.Split(Environment.NewLine);
        if (lines.Length > 80)
            SystemLogText = string.Join(Environment.NewLine, lines.Take(80));
    }

    private async Task ConnectDeviceAsync()
    {
        await _scadaEngine.StartAsync();
        UpdateDeviceConnectionState();
        AppendSystemLog("设备通讯已连接");
        RaiseDeviceConnectionCommandsCanExecute();
    }

    private async Task DisconnectDeviceAsync()
    {
        await _scadaEngine.StopAsync();
        UpdateDeviceConnectionState();
        AppendSystemLog("设备通讯已断开");
        RaiseDeviceConnectionCommandsCanExecute();
    }

    private void RaiseDeviceConnectionCommandsCanExecute()
    {
        ConnectDeviceCommand.RaiseCanExecuteChanged();
        DisconnectDeviceCommand.RaiseCanExecuteChanged();
    }

    private void UpdateOverallTestResult(string? result)
    {
        var code = string.IsNullOrWhiteSpace(result) ? string.Empty : result.Trim().ToUpperInvariant();

        switch (code)
        {
            case "OK":
                OverallTestResultText = "整机合格";
                IsOverallResultOk = true;
                IsOverallResultNg = false;
                IsOverallResultPending = false;
                break;
            case "NG":
            case "TIMEOUT":
            case "超时":
                OverallTestResultText = "整机不良";
                IsOverallResultOk = false;
                IsOverallResultNg = true;
                IsOverallResultPending = false;
                break;
            default:
                OverallTestResultText = "待测试";
                IsOverallResultOk = false;
                IsOverallResultNg = false;
                IsOverallResultPending = true;
                break;
        }
    }

    private static string FormatMesStateDisplay(MesWorkflowState state) =>
        state switch
        {
            MesWorkflowState.Idle => "空闲",
            MesWorkflowState.CheckingStation => "工站检查",
            MesWorkflowState.Testing => "测试中",
            MesWorkflowState.Uploading => "上传中",
            MesWorkflowState.PassingStation => "过站中",
            MesWorkflowState.PassFailed => "过站失败",
            MesWorkflowState.Completed => "已完成",
            MesWorkflowState.Error => "异常",
            _ => state.ToString()
        };

    private static string MapQuality(TagQuality quality) =>
        quality switch
        {
            TagQuality.Good => "OK",
            TagQuality.Bad => "NG",
            TagQuality.NotConnected => "断连",
            _ => quality.ToString()
        };

    private static string EvaluateItemResult(Tag? tag, double? value, TestParameterDefinition param)
    {
        if (tag is null)
            return "-";

        if (tag.Quality != TagQuality.Good)
            return MapQuality(tag.Quality);

        if (!value.HasValue)
            return "-";

        if (param.LowerLimit.HasValue && value < param.LowerLimit)
            return "NG";

        if (param.UpperLimit.HasValue && value > param.UpperLimit)
            return "NG";

        return "OK";
    }

    private static double? TryParseNumeric(object? value) =>
        value switch
        {
            null => null,
            float f => f,
            double d => d,
            int i => i,
            short s => s,
            long l => l,
            decimal m => (double)m,
            string text when double.TryParse(text, out var parsed) => parsed,
            _ => null
        };

    private static string FormatValue(object? value) =>
        value switch
        {
            null => "-",
            float f => f.ToString("0.###"),
            double d => d.ToString("0.###"),
            _ => value.ToString() ?? "-"
        };
}
