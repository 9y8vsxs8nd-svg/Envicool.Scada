using SqlSugar;

namespace Envicool.Scada.Infrastructure.Entities;

[SugarTable("scada_device")]
public sealed class ScadaDeviceEntity
{
    [SugarColumn(IsPrimaryKey = true, Length = 64)]
    public string Id { get; set; } = string.Empty;

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = string.Empty;

    [SugarColumn(Length = 32)]
    public string Protocol { get; set; } = string.Empty;

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? Host { get; set; }

    public int Port { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
