using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Core.Drivers;

public interface IDriver : IAsyncDisposable
{
    string ConnectionId { get; }
    ProtocolType Protocol { get; }
    ConnectionState State { get; }

    Task ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReadResult>> ReadAsync(
        IReadOnlyList<ReadRequest> requests,
        CancellationToken cancellationToken = default);
    Task<WriteResult> WriteAsync(
        WriteRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record ReadRequest(string TagId, string Address, TagDataType DataType);

public sealed record ReadResult(string TagId, object? Value, TagQuality Quality, string? Error = null);

public sealed record WriteRequest(string TagId, string Address, TagDataType DataType, object Value);

public sealed record WriteResult(bool Success, string? Error = null);
