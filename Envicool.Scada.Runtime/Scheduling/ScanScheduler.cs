using Envicool.Scada.Application.Services;
using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Runtime.Drivers;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Runtime.Scheduling;

/// <summary>
/// 扫描调度：按 (设备Id, 扫描周期) 分组，每组独立循环连接设备、批量读点、写回 TagService。
/// </summary>
public sealed class ScanScheduler : IScanScheduler
{
    private readonly ILogger<ScanScheduler> _logger;
    private readonly ITagService _tagService;
    private readonly DriverManager _driverManager;
    private readonly DeviceConnectionCoordinator _connectionCoordinator;
    private readonly IScadaTraceLog _trace;
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;
    private List<Task> _scanTasks = [];

    public ScanScheduler(
        ITagService tagService,
        DriverManager driverManager,
        IScadaTraceLog trace,
        ILogger<ScanScheduler> logger)
    {
        _tagService = tagService;
        _driverManager = driverManager;
        _trace = trace;
        _logger = logger;
        _connectionCoordinator = new DeviceConnectionCoordinator(logger);
    }

    public bool IsRunning { get; private set; }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (IsRunning)
                return Task.CompletedTask;

            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var token = _cts.Token;

            // 同一设备、同一周期的点位合并为一次批量读，减少 Modbus 往返
            var groups = _tagService.Tags
                .GroupBy(t => (t.DeviceId, t.ScanRate))
                .ToList();

            _scanTasks = groups
                .Select(group => RunScanLoopAsync(group.Key.DeviceId, group.ToList(), group.Key.ScanRate, token))
                .ToList();

            IsRunning = true;
            _trace.System("ScanSchedulerStart", $"groups={groups.Count}");
            _logger.LogInformation("Scan scheduler started with {GroupCount} scan group(s).", groups.Count);
        }

        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        Task[] tasks;
        CancellationTokenSource? cts;

        lock (_gate)
        {
            if (!IsRunning)
                return;

            IsRunning = false;
            cts = _cts;
            tasks = _scanTasks.ToArray();
            _scanTasks = [];
            _cts = null;
        }

        if (cts is not null)
        {
            await cts.CancelAsync();
            cts.Dispose();
        }

        try
        {
            await Task.WhenAll(tasks).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when scan loops are cancelled.
        }

        _trace.System("ScanSchedulerStop", "Scan scheduler stopped.");
        _logger.LogInformation("Scan scheduler stopped.");
    }

    private async Task RunScanLoopAsync(
        string deviceId,
        IReadOnlyList<Tag> tags,
        TimeSpan scanRate,
        CancellationToken cancellationToken)
    {
        var device = _tagService.GetDevice(deviceId);
        if (device is null)
        {
            _logger.LogWarning("No device configuration for {DeviceId}; skipping {TagCount} tag(s).", deviceId, tags.Count);
            MarkTagsNotConnected(tags);
            return;
        }

        var settings = DeviceCommunicationSettings.From(device);
        var reconnectDelay = TimeSpan.FromMilliseconds(settings.ReconnectIntervalMs);
        IDriver? driver = null;

        using var timer = new PeriodicTimer(scanRate);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                driver ??= _driverManager.GetOrCreate(device);

                if (!await _connectionCoordinator.EnsureConnectedAsync(
                        driver,
                        device,
                        deviceId,
                        cancellationToken))
                {
                    _trace.Communication(
                        "DeviceConnect",
                        deviceId,
                        false,
                        message: "连接失败，等待重连",
                        deviceId: deviceId);
                    MarkTagsNotConnected(tags);
                    if (!settings.AutoReconnect)
                    {
                        await timer.WaitForNextTickAsync(cancellationToken);
                        continue;
                    }

                    await Task.Delay(reconnectDelay, cancellationToken);
                    reconnectDelay = DeviceConnectionCoordinator.IncreaseBackoff(reconnectDelay, settings);
                    continue;
                }

                reconnectDelay = TimeSpan.FromMilliseconds(settings.ReconnectIntervalMs);
                _trace.Communication(
                    "DeviceConnect",
                    deviceId,
                    true,
                    message: "设备已连接",
                    deviceId: deviceId);

                try
                {
                    using var scanTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var timeoutMs = Math.Clamp(device.TimeoutMs, 500, 120_000);
                    scanTimeout.CancelAfter(timeoutMs);

                    var faulted = await ScanOnceAsync(driver, device, tags, scanTimeout.Token);
                    if (faulted)
                    {
                        _trace.Communication(
                            "DeviceReadFault",
                            deviceId,
                            false,
                            message: "读失败，触发重连",
                            deviceId: deviceId);
                        await DeviceConnectionCoordinator.SafeDisconnectAsync(driver, cancellationToken);
                        MarkTagsNotConnected(tags);
                        await Task.Delay(reconnectDelay, cancellationToken);
                        reconnectDelay = DeviceConnectionCoordinator.IncreaseBackoff(reconnectDelay, settings);
                        continue;
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    _trace.Communication(
                        "DeviceScanTimeout",
                        deviceId,
                        false,
                        message: $"采集超时 {device.TimeoutMs}ms",
                        deviceId: deviceId,
                        durationMs: device.TimeoutMs);
                    _logger.LogWarning("Scan timeout for device {DeviceId} ({TimeoutMs}ms).", deviceId, device.TimeoutMs);
                    await DeviceConnectionCoordinator.SafeDisconnectAsync(driver, cancellationToken);
                    MarkTagsNotConnected(tags);
                    continue;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    _trace.Communication(
                        "DeviceScanError",
                        deviceId,
                        false,
                        message: ex.Message,
                        deviceId: deviceId);
                    _logger.LogWarning(ex, "Scan failed for device {DeviceId}; will reconnect.", deviceId);
                    await DeviceConnectionCoordinator.SafeDisconnectAsync(driver, cancellationToken);
                    MarkTagsBad(tags, ex.Message);
                    await Task.Delay(reconnectDelay, cancellationToken);
                    reconnectDelay = DeviceConnectionCoordinator.IncreaseBackoff(reconnectDelay, settings);
                    continue;
                }

                if (!await timer.WaitForNextTickAsync(cancellationToken))
                    break;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    /// <returns>True when connection should be recycled.</returns>
    private async Task<bool> ScanOnceAsync(
        IDriver driver,
        ConnectionConfig device,
        IReadOnlyList<Tag> tags,
        CancellationToken cancellationToken)
    {
        var readableTags = tags.Where(t => (t.Access & AccessMode.Read) != 0).ToList();
        if (readableTags.Count == 0)
            return false;

        var requests = readableTags
            .Select(t => new ReadRequest(t.Id, t.Address, t.DataType))
            .ToList();

        IReadOnlyList<ReadResult> results;
        try
        {
            results = await driver.ReadAsync(requests, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Batch read threw for device {DeviceId}.", device.Id);
            MarkTagsBad(tags, ex.Message);
            return true;
        }

        _tagService.ApplyReadResults(results);

        if (DeviceConnectionCoordinator.ShouldReconnectAfterRead(results))
            return true;

        if (results.Any(r => r.Quality == TagQuality.Bad)
            && driver.State == ConnectionState.Faulted)
            return true;

        return false;
    }

    private void MarkTagsNotConnected(IReadOnlyList<Tag> tags)
    {
        var timestamp = DateTime.UtcNow;
        foreach (var tag in tags)
            tag.Update(null, null, TagQuality.NotConnected, timestamp);
    }

    private void MarkTagsBad(IReadOnlyList<Tag> tags, string error)
    {
        var timestamp = DateTime.UtcNow;
        foreach (var tag in tags)
            tag.Update(null, null, TagQuality.Bad, timestamp);

        _logger.LogDebug("Tags marked Bad for device group: {Error}", error);
    }
}
