namespace Envicool.Scada.Core.Models;

public sealed class ConnectionConfig
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public ProtocolType Protocol { get; init; }
    public string? Host { get; init; }
    public int Port { get; init; }
    public string? SerialPort { get; init; }
    public int TimeoutMs { get; init; } = 3000;
    public int RetryCount { get; init; } = 3;

    /// <summary>Modbus 站号（单元标识）。</summary>
    public int UnitId { get; init; } = 1;

    /// <summary>Modbus 浮点字节序，如 ABCD、BADC。</summary>
    public string? DataFormat { get; init; }

    /// <summary>Modbus RTU 波特率。</summary>
    public int BaudRate { get; init; } = 9600;

    public int DataBits { get; init; } = 8;

    public string StopBits { get; init; } = "One";

    public string Parity { get; init; } = "None";
}
