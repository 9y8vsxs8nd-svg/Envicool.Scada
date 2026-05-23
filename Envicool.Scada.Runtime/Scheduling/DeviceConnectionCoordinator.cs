using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Runtime.Scheduling;

internal sealed class DeviceConnectionCoordinator
{
    private readonly ILogger _logger;

    public DeviceConnectionCoordinator(ILogger logger) => _logger = logger;

    public async Task<bool> EnsureConnectedAsync(
        IDriver driver,
        ConnectionConfig device,
        string deviceId,
        CancellationToken cancellationToken)
    {
        if (driver.State == ConnectionState.Connected)
            return true;

        var settings = DeviceCommunicationSettings.From(device);
        if (!settings.AutoReconnect && driver.State != ConnectionState.Disconnected)
            return false;

        await SafeDisconnectAsync(driver, cancellationToken);

        try
        {
            await driver.ConnectAsync(cancellationToken);
            if (driver.State == ConnectionState.Connected)
            {
                _logger.LogInformation("Device {DeviceId} connected.", deviceId);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Device {DeviceId} connect failed.", deviceId);
        }

        return false;
    }

    public static async Task SafeDisconnectAsync(IDriver driver, CancellationToken cancellationToken = default)
    {
        try
        {
            await driver.DisconnectAsync(cancellationToken);
        }
        catch
        {
            // Ignore teardown errors during reconnect.
        }
    }

    public static bool ShouldReconnectAfterRead(IReadOnlyList<ReadResult> results) =>
        results.Count > 0
        && results.All(r =>
            r.Quality == TagQuality.NotConnected
            || (r.Quality == TagQuality.Bad
                && r.Error is not null
                && (r.Error.Contains("not connected", StringComparison.OrdinalIgnoreCase)
                    || r.Error.Contains("timeout", StringComparison.OrdinalIgnoreCase)
                    || r.Error.Contains("disconnect", StringComparison.OrdinalIgnoreCase))));

    public static TimeSpan IncreaseBackoff(TimeSpan current, DeviceCommunicationSettings settings)
    {
        var nextMs = Math.Min(current.TotalMilliseconds * 1.5, settings.ReconnectMaxIntervalMs);
        return TimeSpan.FromMilliseconds(Math.Max(nextMs, settings.ReconnectIntervalMs));
    }
}
