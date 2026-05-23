using SqlSugar;

namespace Envicool.Scada.Infrastructure.Entities;

[SugarTable("tag_realtime")]
public sealed class TagRealtimeEntity
{
    [SugarColumn(IsPrimaryKey = true, Length = 128)]
    public string TagId { get; set; } = string.Empty;

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? TagName { get; set; }

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? ValueText { get; set; }

    public double? NumericValue { get; set; }

    [SugarColumn(Length = 32)]
    public string Quality { get; set; } = string.Empty;

    public DateTime TimestampUtc { get; set; }

    public DateTime UpdatedAt { get; set; }
}
