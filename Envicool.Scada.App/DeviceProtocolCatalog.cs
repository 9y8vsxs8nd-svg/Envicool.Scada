using Envicool.Scada.Core;

namespace Envicool.Scada.App;

public static class DeviceProtocolCatalog
{
    public static IReadOnlyList<ProtocolChoice> Choices { get; } =
    [
        new(ProtocolType.ModbusTcp, "Modbus TCP"),
        new(ProtocolType.ModbusRtu, "Modbus RTU")
    ];

    public static void ApplyDefaults(ProtocolType protocol, Action<int> setPort)
    {
        if (protocol == ProtocolType.ModbusTcp)
            setPort(502);
    }
}

public sealed record ProtocolChoice(ProtocolType Type, string Display);
