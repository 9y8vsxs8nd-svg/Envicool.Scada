namespace Envicool.Scada.Drivers.Modbus.Internal;

internal readonly record struct ModbusAddress(ModbusTableType Table, ushort Offset);

internal static class ModbusAddressParser
{
    public static bool TryParse(string address, out ModbusAddress parsed, out string? error)
    {
        parsed = default;
        error = null;

        if (string.IsNullOrWhiteSpace(address))
        {
            error = "Address is empty.";
            return false;
        }

        var parts = address.Split(':', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[1], out var rawOffset) || rawOffset < 0 || rawOffset > ushort.MaxValue)
        {
            error = $"Invalid Modbus address '{address}'. Expected format like HR:0 or IR:30001.";
            return false;
        }

        var table = parts[0].ToUpperInvariant() switch
        {
            "HR" or "HOLDING" => ModbusTableType.HoldingRegister,
            "IR" or "INPUT" => ModbusTableType.InputRegister,
            "C" or "COIL" => ModbusTableType.Coil,
            "DI" or "DISCRETE" => ModbusTableType.DiscreteInput,
            _ => (ModbusTableType)(-1)
        };

        if ((int)table < 0)
        {
            error = $"Unknown Modbus table prefix in '{address}'. Use HR, IR, C, or DI.";
            return false;
        }

        var offset = NormalizeOffset(table, rawOffset);
        parsed = new ModbusAddress(table, (ushort)offset);
        return true;
    }

    /// <summary>
    /// HslCommunication 富文本地址，例如 x=3;0 表示保持寄存器 0。
    /// </summary>
    public static string ToHslAddress(ModbusAddress address) =>
        address.Table switch
        {
            ModbusTableType.HoldingRegister => $"x=3;{address.Offset}",
            ModbusTableType.InputRegister => $"x=4;{address.Offset}",
            ModbusTableType.Coil => $"x=1;{address.Offset}",
            ModbusTableType.DiscreteInput => $"x=2;{address.Offset}",
            _ => $"x=3;{address.Offset}"
        };

    private static int NormalizeOffset(ModbusTableType table, int raw) =>
        table switch
        {
            ModbusTableType.HoldingRegister when raw >= 40001 => raw - 40001,
            ModbusTableType.InputRegister when raw >= 30001 => raw - 30001,
            ModbusTableType.DiscreteInput when raw >= 10001 => raw - 10001,
            ModbusTableType.Coil when raw >= 1 && raw <= 9999 => raw - 1,
            _ => raw
        };
}
