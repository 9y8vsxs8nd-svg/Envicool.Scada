using Envicool.Scada.Application.DependencyInjection;
using Envicool.Scada.Core.Engine;
using Envicool.Scada.Drivers.Modbus.DependencyInjection;
using Envicool.Scada.Runtime.Drivers;
using Envicool.Scada.Runtime.Scheduling;
using Envicool.Scada.Runtime.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Envicool.Scada.Runtime.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers runtime engine, driver manager, and all protocol driver factories.
    /// </summary>
    public static IServiceCollection AddScadaRuntime(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScadaApplication(configuration);

        services.AddModbusDrivers();

        services.AddSingleton<DriverManager>();
        services.AddSingleton<IScanScheduler, ScanScheduler>();
        services.AddSingleton<IScadaEngine, ScadaEngine>();

        return services;
    }

    /// <summary>
    /// Registers runtime without bundled drivers (App composes drivers manually).
    /// </summary>
    public static IServiceCollection AddScadaRuntimeCore(this IServiceCollection services)
    {
        services.AddScadaApplication();
        services.AddSingleton<DriverManager>();
        services.AddSingleton<IScanScheduler, ScanScheduler>();
        services.AddSingleton<IScadaEngine, ScadaEngine>();
        return services;
    }
}
