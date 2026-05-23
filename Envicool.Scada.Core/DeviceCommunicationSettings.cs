namespace Envicool.Scada.Core;

/// <summary>设备通讯层通用参数。</summary>
public sealed class DeviceCommunicationSettings
{
    public bool AutoReconnect { get; init; } = true;

    public int ReconnectIntervalMs { get; init; } = 2_000;

    public int ReconnectMaxIntervalMs { get; init; } = 30_000;

    /// <summary>Modbus 单次批量最大寄存器数（协议上限 125）。</summary>
    public int MaxBatchRegisterCount { get; init; } = 125;

    public static DeviceCommunicationSettings From(Models.ConnectionConfig _) => new();
}
