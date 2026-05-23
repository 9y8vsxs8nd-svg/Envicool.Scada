using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services.Mes;

/// <summary>运行时 MES 上下文（条码、解析后的工位等）。</summary>
public interface IMesRuntimeContext
{
    string? Barcode { get; set; }

    string ResolvedStationCode { get; }

    void ApplyProject(ScadaProject project);
}
