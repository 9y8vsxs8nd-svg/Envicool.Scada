using Envicool.Scada.Infrastructure.Entities;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Infrastructure.Persistence;

/// <summary>mes_test_record：每条码最终测试结果的本机追溯（非过程采样）。</summary>
public sealed class SqliteTestRecordStore : ITestRecordStore
{
    private readonly IScadaLocalDbFactory _factory;
    private readonly ILogger<SqliteTestRecordStore> _logger;

    public SqliteTestRecordStore(IScadaLocalDbFactory factory, ILogger<SqliteTestRecordStore> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task SaveAsync(TestRecordSaveRequest request, CancellationToken cancellationToken = default)
    {
        using var db = _factory.CreateClient();
        await db.Insertable(new TestRecordEntity
        {
            SessionId = request.SessionId,
            Barcode = request.Barcode,
            StationCode = request.StationCode,
            EquipmentNo = request.EquipmentNo,
            Operator = request.Operator,
            Result = request.Result,
            DefectCode = request.DefectCode,
            UploadSuccess = request.UploadSuccess,
            PassSuccess = request.PassSuccess,
            OfflineCached = request.OfflineCached,
            PayloadJson = request.PayloadJson,
            TestTimeUtc = request.TestTimeUtc,
            CreatedAt = DateTime.UtcNow
        }).ExecuteCommandAsync();

        _logger.LogInformation(
            "Test record saved to SQLite. barcode={Barcode}, result={Result}",
            request.Barcode,
            request.Result);
    }
}
