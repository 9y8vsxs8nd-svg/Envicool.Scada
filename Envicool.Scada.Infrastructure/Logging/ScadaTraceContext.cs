namespace Envicool.Scada.Infrastructure.Logging;

public sealed class ScadaTraceContext : IScadaTraceContext
{
    public string OperatorId { get; private set; } = "SYSTEM";

    public string EquipmentNo { get; private set; } = "UNKNOWN";

    public string? SessionId { get; set; }

    public void ApplyProject(string? operatorId, string? equipmentNo, string? machineId)
    {
        OperatorId = string.IsNullOrWhiteSpace(operatorId) ? "SYSTEM" : operatorId.Trim();
        EquipmentNo = string.IsNullOrWhiteSpace(equipmentNo)
            ? (machineId ?? "UNKNOWN")
            : equipmentNo.Trim();
    }
}
