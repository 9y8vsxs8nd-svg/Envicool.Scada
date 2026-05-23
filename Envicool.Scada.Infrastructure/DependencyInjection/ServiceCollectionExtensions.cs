using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Infrastructure.Options;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Envicool.Scada.Infrastructure.DependencyInjection;

/// <summary>注册 SQLite、工程 JSON 仓储、追溯日志等基础设施。</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddScadaInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ScadaDataOptions>(configuration.GetSection(ScadaDataOptions.SectionName));
        services.Configure<ScadaLoggingOptions>(configuration.GetSection(ScadaLoggingOptions.SectionName));

        services.AddSingleton<IScadaTraceContext, ScadaTraceContext>();
        services.AddSingleton<FileScadaTraceLog>();
        services.AddSingleton<SqliteScadaTraceLog>();
        services.AddSingleton<IScadaTraceLog, CompositeScadaTraceLog>();
        services.AddSingleton<IProjectRepository, JsonProjectRepository>();

        services.AddSingleton<IScadaLocalDbFactory, SqliteScadaDbFactory>();
        services.AddSingleton<LocalDbInitializer>();
        services.AddSingleton<ITagDataStore, TagDataStore>();
        services.AddSingleton<ITestRecordStore, SqliteTestRecordStore>();

        return services;
    }

    public static IServiceCollection AddScadaInfrastructure(this IServiceCollection services) =>
        services.AddScadaInfrastructure(new ConfigurationBuilder().Build());

    public static IServiceCollection AddScadaSerilog(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var logDir = configuration?["ScadaLogging:LogDirectory"] ?? "logs";
        if (!Path.IsPathRooted(logDir))
            logDir = Path.Combine(AppContext.BaseDirectory, logDir);
        Directory.CreateDirectory(logDir);

        var retainDays = 30;
        if (configuration is not null
            && int.TryParse(configuration["ScadaLogging:RetainDays"], out var days)
            && days > 0)
            retainDays = days;

        var minLevelText = configuration?["Serilog:MinimumLevel"] ?? "Debug";
        if (!Enum.TryParse<Serilog.Events.LogEventLevel>(minLevelText, ignoreCase: true, out var minLevel))
            minLevel = Serilog.Events.LogEventLevel.Debug;

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Is(minLevel)
            .WriteTo.Console()
            .WriteTo.File(
                Path.Combine(logDir, "system-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: retainDays)
            .CreateLogger();

        services.AddLogging(builder => builder.AddSerilog(dispose: true));
        return services;
    }
}
