using SqlSugar;

namespace Envicool.Scada.Infrastructure.Entities;

[SugarTable("scada_tag")]
public sealed class ScadaTagEntity
{
    [SugarColumn(IsPrimaryKey = true, Length = 128)]
    public string Id { get; set; } = string.Empty;

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = string.Empty;

    [SugarColumn(Length = 64)]
    public string DeviceId { get; set; } = string.Empty;

    [SugarColumn(Length = 256)]
    public string Address { get; set; } = string.Empty;

    [SugarColumn(Length = 32)]
    public string DataType { get; set; } = string.Empty;

    public int ScanRateMs { get; set; } = 500;
}
