using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Runtime.Drivers;

/// <summary>
/// 按设备 Id 缓存协议驱动实例（Modbus TCP/RTU 等），由注册的 IDriverFactory 创建。
/// </summary>
public sealed class DriverManager
{
    private readonly IEnumerable<IDriverFactory> _factories;
    private readonly Dictionary<string, IDriver> _drivers = new(StringComparer.OrdinalIgnoreCase);

    public DriverManager(IEnumerable<IDriverFactory> factories)
    {
        _factories = factories;
    }

    public IDriver GetOrCreate(ConnectionConfig config)
    {
        if (_drivers.TryGetValue(config.Id, out var existing))
            return existing;

        var factory = _factories.FirstOrDefault(f => f.CanCreate(config.Protocol))
            ?? throw new InvalidOperationException($"No driver factory registered for protocol {config.Protocol}.");

        var driver = factory.Create(config);
        _drivers[config.Id] = driver;
        return driver;
    }

    public IReadOnlyCollection<IDriver> ActiveDrivers => _drivers.Values.ToList();

    public async Task DisconnectAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var driver in _drivers.Values)
        {
            await driver.DisconnectAsync(cancellationToken);
            await driver.DisposeAsync();
        }

        _drivers.Clear();
    }
}
