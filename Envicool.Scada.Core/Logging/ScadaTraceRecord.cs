namespace Envicool.Scada.Core.Logging;

/// <summary>统一追溯记录（操作/通讯 JSON 行；系统日志由 Serilog 输出）。</summary>
public sealed class ScadaTraceRecord
{
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;

    public ScadaLogCategory Category { get; init; }

    public string Action { get; init; } = string.Empty;

    public string? Operator { get; init; }

    public string? Barcode { get; init; }

    public string? StationCode { get; init; }

    public string? EquipmentNo { get; init; }

    public string? Result { get; init; }

    public bool? Success { get; init; }

    public string? Message { get; init; }

    public string? DeviceId { get; init; }

    public string? Target { get; init; }

    public long? DurationMs { get; init; }

    public string? SessionId { get; init; }

    public Dictionary<string, string>? Extra { get; init; }
}
