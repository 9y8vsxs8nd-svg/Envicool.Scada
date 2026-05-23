using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services.Mes;

/// <summary>
/// 单次过站会话上下文：当前条码、解析后的工位编码（优先 StationCode，否则 MachineId）。
/// </summary>
public sealed class MesRuntimeContext : IMesRuntimeContext
{
    public string? Barcode { get; set; }

    public string ResolvedStationCode { get; private set; } = string.Empty;

    public void ApplyProject(ScadaProject project)
    {
        var mes = project.Mes;
        ResolvedStationCode = !string.IsNullOrWhiteSpace(mes.StationCode)
            ? mes.StationCode.Trim()
            : project.MachineId.Trim();
    }
}
