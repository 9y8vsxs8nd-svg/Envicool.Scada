namespace Envicool.Scada.Infrastructure.Logging;

/// <summary>当前追溯上下文（操作员、设备、会话等）。</summary>
public interface IScadaTraceContext
{
    string OperatorId { get; }

    string EquipmentNo { get; }

    string? SessionId { get; set; }

    void ApplyProject(string? operatorId, string? equipmentNo, string? machineId);
}
