using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using HslCommunication.Core;

namespace Envicool.Scada.Drivers.Modbus.Internal;

internal static class ModbusBatchReader
{
    public static IReadOnlyList<ReadResult> Read(
        IReadWriteNet client,
        IReadOnlyList<ReadRequest> requests,
        int maxBatchRegisters)
    {
        if (requests.Count == 0)
            return [];

        if (requests.Count == 1)
            return [HslModbusOperations.Read(client, requests[0])];

        var results = new Dictionary<string, ReadResult>(StringComparer.OrdinalIgnoreCase);
        var valid = new List<(ReadRequest Request, ModbusAddress Address)>();

        foreach (var request in requests)
        {
            if (!ModbusAddressParser.TryParse(request.Address, out var address, out var error))
            {
                results[request.TagId] = new ReadResult(request.TagId, null, TagQuality.Bad, error);
                continue;
            }

            valid.Add((request, address));
        }

        foreach (var tableGroup in valid.GroupBy(v => v.Address.Table))
        {
            var ordered = tableGroup.OrderBy(v => v.Address.Offset).ToList();
            foreach (var chunk in BuildChunks(ordered, maxBatchRegisters))
                ReadChunk(client, chunk, results);
        }

        return requests
            .Select(r => results.TryGetValue(r.TagId, out var result)
                ? result
                : new ReadResult(r.TagId, null, TagQuality.Bad, "Batch read missing result."))
            .ToList();
    }

    private static IEnumerable<List<(ReadRequest Request, ModbusAddress Address)>> BuildChunks(
        List<(ReadRequest Request, ModbusAddress Address)> ordered,
        int maxBatchRegisters)
    {
        if (ordered.Count == 0)
            yield break;

        var chunk = new List<(ReadRequest Request, ModbusAddress Address)> { ordered[0] };
        var chunkEnd = ordered[0].Address.Offset;

        for (var i = 1; i < ordered.Count; i++)
        {
            var item = ordered[i];
            var start = item.Address.Offset;
            var span = start + 1 - chunk[0].Address.Offset;

            if (CanBatchRegister(item)
                && start == chunkEnd + 1
                && span <= maxBatchRegisters)
            {
                chunk.Add(item);
                chunkEnd = start;
            }
            else
            {
                yield return chunk;
                chunk = [item];
                chunkEnd = start;
            }
        }

        yield return chunk;
    }

    private static void ReadChunk(
        IReadWriteNet client,
        List<(ReadRequest Request, ModbusAddress Address)> chunk,
        Dictionary<string, ReadResult> results)
    {
        if (chunk.Any(c => !CanBatchRegister(c) || IsBitTable(c.Address.Table)))
        {
            foreach (var item in chunk)
                results[item.Request.TagId] = HslModbusOperations.Read(client, item.Request);
            return;
        }

        var start = chunk[0].Address.Offset;
        var length = (ushort)(chunk[^1].Address.Offset - start + 1);
        var hslStart = ModbusAddressParser.ToHslAddress(
            new ModbusAddress(chunk[0].Address.Table, start));

        var read = client.ReadInt16(hslStart, length);
        if (!read.IsSuccess)
        {
            foreach (var item in chunk)
                results[item.Request.TagId] = new ReadResult(item.Request.TagId, null, TagQuality.Bad, read.Message);
            return;
        }

        var buffer = read.Content ?? Array.Empty<short>();
        foreach (var item in chunk)
        {
            var index = item.Address.Offset - start;
            if (index < 0 || index >= buffer.Length)
            {
                results[item.Request.TagId] = new ReadResult(item.Request.TagId, null, TagQuality.Bad, "Batch index out of range.");
                continue;
            }

            object? value = item.Request.DataType switch
            {
                TagDataType.Int16 => buffer[index],
                TagDataType.UInt16 => (ushort)buffer[index],
                TagDataType.Bool => buffer[index] != 0,
                _ => null
            };

            results[item.Request.TagId] = value is null
                ? HslModbusOperations.Read(client, item.Request)
                : new ReadResult(item.Request.TagId, value, TagQuality.Good);
        }
    }

    private static bool IsBitTable(ModbusTableType table) =>
        table is ModbusTableType.Coil or ModbusTableType.DiscreteInput;

    private static bool CanBatchRegister((ReadRequest Request, ModbusAddress Address) item) =>
        item.Request.DataType is TagDataType.Int16 or TagDataType.UInt16 or TagDataType.Bool;
}
