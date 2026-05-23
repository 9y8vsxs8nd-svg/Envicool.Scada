using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services;

public interface IProjectStore
{
    ScadaProject? Current { get; }
    Task<ScadaProject> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ScadaProject project, CancellationToken cancellationToken = default);
    string ResolvedPath { get; }
}
