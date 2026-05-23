using Envicool.Scada.Core;
using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Infrastructure.Persistence;

public interface IProjectRepository
{
    Task<ScadaProject?> LoadAsync(string path, CancellationToken cancellationToken = default);
    Task SaveAsync(ScadaProject project, string path, CancellationToken cancellationToken = default);
}

public sealed class ScadaProject
{
    public required string Name { get; init; }
    public string MachineId { get; init; } = "DEFAULT";
    public List<ConnectionConfig> Devices { get; init; } = [];
    public List<TagDefinition> Tags { get; init; } = [];
    public MesConfig Mes { get; init; } = new();
    public UploadConfig Upload { get; init; } = new();

    /// <summary>当前启用的产品型号 Id（工人界面仅显示名称）。</summary>
    public string ActiveProductModelId { get; init; } = string.Empty;

    /// <summary>按产品型号维护的测试项参数（标准值、上下限、单位）。</summary>
    public List<ProductModelConfig> ProductModels { get; init; } = [];
}

/// <summary>产品型号及其测试参数集。</summary>
public sealed class ProductModelConfig
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public List<TestParameterDefinition> Parameters { get; init; } = [];
}

/// <summary>单条测试项参数定义。</summary>
public sealed class TestParameterDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Unit { get; init; } = string.Empty;
    public double? StandardValue { get; init; }
    public double? LowerLimit { get; init; }
    public double? UpperLimit { get; init; }

    /// <summary>关联采集点位 Id（可选）。</summary>
    public string LinkedTagId { get; init; } = string.Empty;
}

/// <summary>MES 对接与过站相关配置。</summary>
public sealed class MesConfig
{
    /// <summary>是否启用 MES 对接（总开关）。</summary>
    public bool Enabled { get; init; }

    /// <summary>是否上传测试数据（为 false 时跳过 Id 以 test. 开头的点位）。</summary>
    public bool UploadTestData { get; init; }

    /// <summary>是否由 MES 自动过站（预留，需配合过站 API）。</summary>
    public bool AutoPassStation { get; init; }

    /// <summary>是否只上传合格数据（仅周期遥测；过站测试 OK/NG 均上传）。</summary>
    public bool OnlyQualifiedData { get; init; } = true;

    /// <summary>是否启用周期遥测上传（与过站流程独立）。</summary>
    public bool EnablePeriodicTelemetry { get; init; }

    /// <summary>MES HTTP 超时（毫秒）。</summary>
    public int TimeoutMs { get; init; } = 10_000;

    /// <summary>周期遥测地址，支持 {machineId}、{stationCode}、{barcode}。</summary>
    public string ApiUrl { get; init; } = "http://127.0.0.1:8080/api/mes/telemetry/{stationCode}";

    /// <summary>工站检查，支持 {machineId}、{stationCode}、{barcode}。</summary>
    public string StationCheckUrl { get; init; } = "http://127.0.0.1:8080/api/mes/station/check";

    /// <summary>测试结果上传（OK/NG），支持占位符。</summary>
    public string TestUploadUrl { get; init; } = "http://127.0.0.1:8080/api/mes/test/upload";

    /// <summary>自动过站（通常仅 OK 后调用）。</summary>
    public string PassStationUrl { get; init; } = "http://127.0.0.1:8080/api/mes/pass";

    /// <summary>MES 鉴权 Token（Bearer）。</summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>当前工位编码。</summary>
    public string StationCode { get; init; } = string.Empty;

    /// <summary>单次测试最大时长（秒），超时自动终止并上报 TIMEOUT。</summary>
    public int TestTimeoutSeconds { get; init; } = 60;

    /// <summary>操作员（标准 JSON operator）。</summary>
    public string OperatorId { get; init; } = string.Empty;

    /// <summary>设备编号（标准 JSON equipmentNo，空则用 machineId）。</summary>
    public string EquipmentNo { get; init; } = string.Empty;
}

public sealed class TagDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string DeviceId { get; init; }
    public required string Address { get; init; }
    public TagDataType DataType { get; init; }
    public int ScanRateMs { get; init; } = 500;
    public AccessMode Access { get; init; } = AccessMode.Read;
    public bool UploadEnabled { get; init; }

    /// <summary>工程倍率，显示/上传值 = 原始值 × Scale。</summary>
    public double Scale { get; init; } = 1.0;

    public string Unit { get; init; } = string.Empty;
}

public sealed class UploadConfig
{
    public int IntervalMs { get; init; } = 1000;
    public HttpUploadSettings Http { get; init; } = new();
}

public sealed class HttpUploadSettings
{
    public bool Enabled { get; init; }
    public string UrlTemplate { get; init; } = "http://127.0.0.1:8080/api/telemetry/{machineId}";
    public string Method { get; init; } = "POST";
    public Dictionary<string, string> Headers { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Options { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
