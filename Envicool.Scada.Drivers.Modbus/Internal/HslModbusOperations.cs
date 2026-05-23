using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using HslCommunication;
using HslCommunication.Core;

namespace Envicool.Scada.Drivers.Modbus.Internal;

internal static class HslModbusOperations
{
    private const ushort DefaultStringLength = 32;
    public static ReadResult Read(IReadWriteNet client, ReadRequest request)
    {
        if (!ModbusAddressParser.TryParse(request.Address, out var address, out var parseError))
            return new ReadResult(request.TagId, null, TagQuality.Bad, parseError);

        var hslAddress = ModbusAddressParser.ToHslAddress(address);
        var (value, error) = ReadTyped(client, hslAddress, request.DataType);
        return error is null
            ? new ReadResult(request.TagId, value, TagQuality.Good)
            : new ReadResult(request.TagId, null, TagQuality.Bad, error);
    }

    public static WriteResult Write(IReadWriteNet client, WriteRequest request)
    {
        if (!ModbusAddressParser.TryParse(request.Address, out var address, out var parseError))
            return new WriteResult(false, parseError);

        var hslAddress = ModbusAddressParser.ToHslAddress(address);
        var result = WriteTyped(client, hslAddress, request.DataType, request.Value);
        return result.IsSuccess
            ? new WriteResult(true)
            : new WriteResult(false, result.Message);
    }

    private static (object? Value, string? Error) ReadTyped(
        IReadWriteNet client,
        string address,
        TagDataType dataType)
    {
        return dataType switch
        {
            TagDataType.Bool => From(client.ReadBool(address)),
            TagDataType.Int16 => From(client.ReadInt16(address)),
            TagDataType.UInt16 => From(client.ReadUInt16(address)),
            TagDataType.Int32 => From(client.ReadInt32(address)),
            TagDataType.UInt32 => From(client.ReadUInt32(address)),
            TagDataType.Float => From(client.ReadFloat(address)),
            TagDataType.Double => From(client.ReadDouble(address)),
            TagDataType.String => From(client.ReadString(address, DefaultStringLength)),
            _ => (null, $"Unsupported data type {dataType}.")
        };
    }

    private static OperateResult WriteTyped(
        IReadWriteNet client,
        string address,
        TagDataType dataType,
        object value)
    {
        return dataType switch
        {
            TagDataType.Bool => client.Write(address, Convert.ToBoolean(value)),
            TagDataType.Int16 => client.Write(address, Convert.ToInt16(value)),
            TagDataType.UInt16 => client.Write(address, Convert.ToUInt16(value)),
            TagDataType.Int32 => client.Write(address, Convert.ToInt32(value)),
            TagDataType.UInt32 => client.Write(address, Convert.ToUInt32(value)),
            TagDataType.Float => client.Write(address, Convert.ToSingle(value)),
            TagDataType.Double => client.Write(address, Convert.ToDouble(value)),
            TagDataType.String => client.Write(address, value?.ToString() ?? string.Empty),
            _ => new OperateResult { IsSuccess = false, Message = $"Unsupported data type {dataType}." }
        };
    }

    private static (object? Value, string? Error) From<T>(OperateResult<T> result) =>
        result.IsSuccess ? (result.Content, null) : (null, result.Message);
}
