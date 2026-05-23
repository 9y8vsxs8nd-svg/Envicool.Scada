using Envicool.Scada.Core.Drivers;
using Microsoft.Extensions.DependencyInjection;

namespace Envicool.Scada.Drivers.Modbus.DependencyInjection;

/// <summary>向 Runtime 的 DriverManager 注册 Modbus TCP/RTU 驱动工厂。</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddModbusDrivers(this IServiceCollection services)
    {
        services.AddSingleton<IDriverFactory, ModbusDriverFactory>();
        return services;
    }
}
