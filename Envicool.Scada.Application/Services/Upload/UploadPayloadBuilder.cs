using System.Text.Json;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services.Upload;

internal static class UploadPayloadBuilder
{
    public static string Build(
        IReadOnlyList<Tag> tags,
        ScadaProject project,
        string resolvedStationCode,
        string? barcode) =>
        JsonSerializer.Serialize(new
        {
            machineId = project.MachineId,
            stationCode = resolvedStationCode,
            barcode,
            timestampUtc = DateTime.UtcNow,
            mes = new
            {
                project.Mes.AutoPassStation,
                project.Mes.OnlyQualifiedData,
                project.Mes.UploadTestData
            },
            tags = tags.ToDictionary(
                t => t.Id,
                t => new
                {
                    name = t.Name,
                    value = t.Value,
                    quality = t.Quality.ToString(),
                    timestampUtc = t.Timestamp
                },
                StringComparer.OrdinalIgnoreCase)
        });
}
