using SqlSugar;

namespace Envicool.Scada.Infrastructure.Entities;

[SugarTable("log_communication")]
public sealed class CommunicationLogEntity
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public DateTime TimestampUtc { get; set; }

    [SugarColumn(Length = 64)]
    public string Action { get; set; } = string.Empty;

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? Target { get; set; }

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? DeviceId { get; set; }

    public bool Success { get; set; }

    public long? DurationMs { get; set; }

    [SugarColumn(Length = 32, IsNullable = true)]
    public string? SessionId { get; set; }

    [SugarColumn(ColumnDataType = "TEXT", IsNullable = true)]
    public string? Message { get; set; }
}
