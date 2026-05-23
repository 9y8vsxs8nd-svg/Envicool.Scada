using SqlSugar;

namespace Envicool.Scada.Infrastructure.Entities;

/// <summary>MES 测试记录本地缓存（上传/过站状态可追溯）。</summary>
[SugarTable("mes_test_record")]
public sealed class TestRecordEntity
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 32)]
    public string SessionId { get; set; } = string.Empty;

    [SugarColumn(Length = 128)]
    public string Barcode { get; set; } = string.Empty;

    [SugarColumn(Length = 64)]
    public string StationCode { get; set; } = string.Empty;

    [SugarColumn(Length = 64)]
    public string EquipmentNo { get; set; } = string.Empty;

    [SugarColumn(Length = 64)]
    public string Operator { get; set; } = string.Empty;

    [SugarColumn(Length = 16)]
    public string Result { get; set; } = string.Empty;

    [SugarColumn(Length = 64, IsNullable = true)]
    public string? DefectCode { get; set; }

    public bool UploadSuccess { get; set; }

    public bool PassSuccess { get; set; }

    public bool OfflineCached { get; set; }

    [SugarColumn(ColumnDataType = "TEXT")]
    public string PayloadJson { get; set; } = string.Empty;

    public DateTime TestTimeUtc { get; set; }

    public DateTime CreatedAt { get; set; }
}
