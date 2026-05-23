using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services.Mes;

internal static class MesUrlResolver
{
    public static string Resolve(
        string template,
        ScadaProject project,
        IMesRuntimeContext runtime) =>
        (template ?? string.Empty)
            .Replace("{machineId}", project.MachineId, StringComparison.OrdinalIgnoreCase)
            .Replace("{stationCode}", runtime.ResolvedStationCode, StringComparison.OrdinalIgnoreCase)
            .Replace("{barcode}", runtime.Barcode ?? string.Empty, StringComparison.OrdinalIgnoreCase);
}
