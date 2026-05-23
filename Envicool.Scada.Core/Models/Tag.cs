namespace Envicool.Scada.Core.Models;

public sealed class Tag
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string DeviceId { get; init; }
    public required string Address { get; init; }
    public TagDataType DataType { get; init; }
    public TimeSpan ScanRate { get; init; } = TimeSpan.FromMilliseconds(500);
    public AccessMode Access { get; init; } = AccessMode.Read;
    public bool UploadEnabled { get; init; }

    /// <summary>工程值 = 原始值 × 倍率。</summary>
    public double Scale { get; init; } = 1.0;

    public string Unit { get; init; } = string.Empty;

    public object? RawValue { get; private set; }
    public object? Value { get; private set; }
    public TagQuality Quality { get; private set; } = TagQuality.NotConnected;
    public DateTime Timestamp { get; private set; }

    public event EventHandler? Changed;

    public void Update(object? rawValue, object? value, TagQuality quality, DateTime timestamp)
    {
        RawValue = rawValue;
        Value = value;
        Quality = quality;
        Timestamp = timestamp;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
