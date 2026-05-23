using System.Text.Json;
using Envicool.Scada.Core.Mes;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services.Mes;

internal static class MesStandardPayloadBuilder
{
    public static string BuildStationCheck(ScadaProject project, IMesRuntimeContext runtime)
    {
        var payload = new MesStandardPayload
        {
            Barcode = runtime.Barcode ?? string.Empty,
            StationCode = runtime.ResolvedStationCode,
            TestTime = DateTime.UtcNow.ToString("O"),
            Result = "CHECK",
            DefectCode = string.Empty,
            Operator = project.Mes.OperatorId,
            EquipmentNo = ResolveEquipmentNo(project)
        };
        return Serialize(payload);
    }

    public static string BuildTestUpload(
        TestOutcome outcome,
        IReadOnlyList<Tag> tags,
        ScadaProject project,
        IMesRuntimeContext runtime,
        string? defectCodeOverride = null)
    {
        var payload = CreateBase(outcome, project, runtime, defectCodeOverride);
        payload = payload with
        {
            Measurements = BuildMeasurements(tags, project.Mes)
        };
        return Serialize(payload);
    }

    public static string BuildPassStation(
        TestOutcome outcome,
        ScadaProject project,
        IMesRuntimeContext runtime,
        bool forcePass = false,
        string? forceReason = null)
    {
        var payload = CreateBase(outcome, project, runtime);
        payload = payload with
        {
            PassType = forcePass ? "FORCE" : "AUTO",
            ForcePass = forcePass ? true : null,
            ForceReason = forcePass ? forceReason : null
        };
        return Serialize(payload);
    }

    private static MesStandardPayload CreateBase(
        TestOutcome outcome,
        ScadaProject project,
        IMesRuntimeContext runtime,
        string? defectCodeOverride = null)
    {
        var result = MapResult(outcome);
        var defect = defectCodeOverride ?? string.Empty;

        return new MesStandardPayload
        {
            Barcode = runtime.Barcode ?? string.Empty,
            StationCode = runtime.ResolvedStationCode,
            TestTime = DateTime.UtcNow.ToString("O"),
            Result = result,
            DefectCode = defect,
            Operator = project.Mes.OperatorId,
            EquipmentNo = ResolveEquipmentNo(project)
        };
    }

    private static Dictionary<string, MesMeasurementValue> BuildMeasurements(
        IEnumerable<Tag> tags,
        MesConfig mes) =>
        SelectTestTags(tags, mes).ToDictionary(
            t => t.Id,
            t => new MesMeasurementValue
            {
                Value = t.Value,
                Quality = t.Quality.ToString()
            },
            StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<Tag> SelectTestTags(IEnumerable<Tag> tags, MesConfig mes)
    {
        var query = tags.Where(t => t.UploadEnabled);
        if (!mes.UploadTestData)
            query = query.Where(t => !t.Id.StartsWith("test.", StringComparison.OrdinalIgnoreCase));
        return query;
    }

    private static string ResolveEquipmentNo(ScadaProject project) =>
        string.IsNullOrWhiteSpace(project.Mes.EquipmentNo)
            ? project.MachineId
            : project.Mes.EquipmentNo.Trim();

    private static string MapResult(TestOutcome outcome) =>
        outcome switch
        {
            TestOutcome.Ok => "OK",
            TestOutcome.Ng => "NG",
            TestOutcome.Timeout => "TIMEOUT",
            _ => "NG"
        };

    private static string Serialize(MesStandardPayload payload) =>
        JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = null,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });
}
