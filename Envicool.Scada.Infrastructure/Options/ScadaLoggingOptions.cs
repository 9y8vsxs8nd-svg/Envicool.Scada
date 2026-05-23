namespace Envicool.Scada.Infrastructure.Options;

public sealed class ScadaLoggingOptions
{
    public const string SectionName = "ScadaLogging";

    public string LogDirectory { get; init; } = "logs";

    public int RetainDays { get; init; } = 30;

    /// <summary>可选 Seq 地址，留空则不写入 Seq。</summary>
    public string? SeqUrl { get; init; }

    public string? SeqApiKey { get; init; }
}
