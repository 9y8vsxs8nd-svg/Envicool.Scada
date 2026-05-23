using System.Text.Json.Serialization;

namespace Envicool.Scada.Core.Mes;

/// <summary>MES 标准过站/上传 JSON（字段名固定，便于验收对接）。</summary>
public sealed record MesStandardPayload
{
    [JsonPropertyName("barcode")]
    public required string Barcode { get; init; }

    [JsonPropertyName("stationCode")]
    public required string StationCode { get; init; }

    [JsonPropertyName("testTime")]
    public required string TestTime { get; init; }

    [JsonPropertyName("result")]
    public required string Result { get; init; }

    [JsonPropertyName("defectCode")]
    public string DefectCode { get; init; } = string.Empty;

    [JsonPropertyName("operator")]
    public string Operator { get; init; } = string.Empty;

    [JsonPropertyName("equipmentNo")]
    public required string EquipmentNo { get; init; }

    [JsonPropertyName("measurements")]
    public Dictionary<string, MesMeasurementValue>? Measurements { get; init; }

    [JsonPropertyName("passType")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PassType { get; init; }

    [JsonPropertyName("forcePass")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ForcePass { get; init; }

    [JsonPropertyName("forceReason")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ForceReason { get; init; }
}

public sealed class MesMeasurementValue
{
    [JsonPropertyName("value")]
    public object? Value { get; init; }

    [JsonPropertyName("quality")]
    public string? Quality { get; init; }
}
