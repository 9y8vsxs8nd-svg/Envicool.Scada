using Envicool.Scada.Infrastructure.Entities;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Envicool.Scada.Infrastructure.Persistence;

public sealed class LocalDbInitializer
{
    private readonly IScadaLocalDbFactory _factory;
    private readonly ILogger<LocalDbInitializer> _logger;

    public LocalDbInitializer(IScadaLocalDbFactory factory, ILogger<LocalDbInitializer> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public void Initialize()
    {
        try
        {
            using var db = _factory.CreateClient();
            db.CodeFirst.InitTables(
                typeof(ScadaDeviceEntity),
                typeof(ScadaTagEntity),
                typeof(TagRealtimeEntity),
                typeof(TestRecordEntity),
                typeof(OperationLogEntity),
                typeof(CommunicationLogEntity));
            _logger.LogInformation("SQLite local database initialized: {Path}", _factory.DatabasePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SQLite local database initialization failed.");
            throw;
        }
    }
}
