namespace Envicool.Scada.Infrastructure.Persistence;

/// <summary>
/// 本地保存「本条码最终一次」测试结论的追溯副本（与 MES API 上传同一次会话）。
/// 业务库入库由 MES 服务端接收 API 后写入 SQL Server，客户端不直连。
/// </summary>
public interface ITestRecordStore
{
    Task SaveAsync(TestRecordSaveRequest request, CancellationToken cancellationToken = default);
}

public sealed class TestRecordSaveRequest
{
    public required string SessionId { get; init; }
    public required string Barcode { get; init; }
    public required string StationCode { get; init; }
    public required string EquipmentNo { get; init; }
    public required string Operator { get; init; }
    public required string Result { get; init; }
    public string? DefectCode { get; init; }
    public bool UploadSuccess { get; init; }
    public bool PassSuccess { get; init; }
    public bool OfflineCached { get; init; }
    public required string PayloadJson { get; init; }
    public DateTime TestTimeUtc { get; init; }
}
