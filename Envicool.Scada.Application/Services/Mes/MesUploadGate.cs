using Envicool.Scada.Core;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Application.Services.Mes;

internal static class MesUploadGate
{
    public static bool CanStartUpload(MesConfig mes) => mes.Enabled;

    public static bool TryValidateBeforeUpload(
        ScadaProject project,
        IMesRuntimeContext runtime,
        ILogger logger,
        out string? blockReason)
    {
        blockReason = null;
        var mes = project.Mes;

        if (!mes.Enabled)
        {
            blockReason = "MES disabled.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(mes.ApiUrl))
        {
            blockReason = "MES API URL is empty.";
            return false;
        }

        return true;
    }

    public static IReadOnlyList<Tag> FilterTagsForUpload(
        IEnumerable<Tag> tags,
        MesConfig mes)
    {
        var query = tags.Where(t => t.UploadEnabled);

        if (!mes.UploadTestData)
            query = query.Where(t => !t.Id.StartsWith("test.", StringComparison.OrdinalIgnoreCase));

        if (mes.OnlyQualifiedData)
            query = query.Where(t => t.Quality == TagQuality.Good);

        return query.ToList();
    }
}
