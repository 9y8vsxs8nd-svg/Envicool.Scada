using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Application.Services;

public interface ITagService
{
    IReadOnlyList<Tag> Tags { get; }
    IReadOnlyList<ConnectionConfig> Devices { get; }
    Tag? GetById(string tagId);
    ConnectionConfig? GetDevice(string deviceId);
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task ReloadProjectAsync(CancellationToken cancellationToken = default);
    void ApplyReadResults(IReadOnlyList<ReadResult> results);
    Task<bool> WriteAsync(string tagId, object value, CancellationToken cancellationToken = default);
}
