using Envicool.Scada.Application.Services;
using Envicool.Scada.Core.Engine;
using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Runtime.Drivers;
using Envicool.Scada.Runtime.Scheduling;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Runtime.Services;

/// <summary>
/// 采集引擎门面：启停时串联 TagService（加载工程）→ ScanScheduler（周期读）→ HttpUploadService（遥测上报）。
/// </summary>
public sealed class ScadaEngine : IScadaEngine
{
    private readonly ILogger<ScadaEngine> _logger;
    private readonly ITagService _tagService;
    private readonly IScanScheduler _scanScheduler;
    private readonly DriverManager _driverManager;
    private readonly IUploadService _uploadService;
    private readonly IScadaTraceLog _trace;

    public ScadaEngine(
        ITagService tagService,
        IScanScheduler scanScheduler,
        DriverManager driverManager,
        IUploadService uploadService,
        IScadaTraceLog trace,
        ILogger<ScadaEngine> logger)
    {
        _tagService = tagService;
        _scanScheduler = scanScheduler;
        _driverManager = driverManager;
        _uploadService = uploadService;
        _trace = trace;
        _logger = logger;
    }

    public bool IsRunning { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (IsRunning)
            return;

        await _tagService.InitializeAsync(cancellationToken);
        await _scanScheduler.StartAsync(cancellationToken);
        await _uploadService.StartAsync(cancellationToken);
        IsRunning = true;
        _trace.System(
            "EngineStart",
            $"Devices={_tagService.Devices.Count}, Tags={_tagService.Tags.Count}");
        _logger.LogInformation(
            "SCADA engine started. Devices: {DeviceCount}, Tags: {TagCount}",
            _tagService.Devices.Count,
            _tagService.Tags.Count);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!IsRunning)
            return;

        await _uploadService.StopAsync(cancellationToken);
        await _scanScheduler.StopAsync(cancellationToken);
        await _driverManager.DisconnectAllAsync(cancellationToken);
        IsRunning = false;
        _trace.System("EngineStop", "SCADA engine stopped.");
        _logger.LogInformation("SCADA engine stopped.");
    }
}
