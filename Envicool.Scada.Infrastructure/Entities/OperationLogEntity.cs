using SqlSugar;

namespace Envicool.Scada.Infrastructure.Entities;

[SugarTable("log_operation")]
public sealed class OperationLogEntity
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public DateTime TimestampUtc { get; set; }

    [SugarColumn(Length = 64)]
    public string Action { get; set; } = string.Empty;

    [SugarColumn(Length = 64, IsNullable = true)]
    public string? Operator { get; set; }

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? Barcode { get; set; }

    [SugarColumn(Length = 64, IsNullable = true)]
    public string? StationCode { get; set; }

    [SugarColumn(Length = 64, IsNullable = true)]
    public string? EquipmentNo { get; set; }

    [SugarColumn(Length = 16, IsNullable = true)]
    public string? Result { get; set; }

    public bool Success { get; set; }

    [SugarColumn(Length = 32, IsNullable = true)]
    public string? SessionId { get; set; }

    [SugarColumn(ColumnDataType = "TEXT", IsNullable = true)]
    public string? Message { get; set; }
}
