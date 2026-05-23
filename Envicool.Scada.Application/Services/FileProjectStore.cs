using Envicool.Scada.Infrastructure.Options;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Envicool.Scada.Application.Services;

/// <summary>
/// 工程配置门面：路径来自 appsettings ScadaProject:Path，读写经 JsonProjectRepository 落盘 JSON。
/// </summary>
public sealed class FileProjectStore : IProjectStore
{
    private readonly IProjectRepository _repository;
    private readonly ILogger<FileProjectStore> _logger;
    private readonly string _path;

    public FileProjectStore(
        IProjectRepository repository,
        IOptions<ScadaProjectOptions> options,
        ILogger<FileProjectStore> logger)
    {
        _repository = repository;
        _logger = logger;
        _path = ResolvePath(options.Value.Path);
    }

    public ScadaProject? Current { get; private set; }

    public string ResolvedPath => _path;

    public async Task<ScadaProject> LoadAsync(CancellationToken cancellationToken = default)
    {
        var project = await _repository.LoadAsync(_path, cancellationToken);
        if (project is not null)
        {
            Current = project;
            _logger.LogInformation("Loaded SCADA project from {Path}.", _path);
            return project;
        }

        _logger.LogWarning("Project file not found at {Path}, using built-in demo project.", _path);
        Current = CreateDemoProject();
        return Current;
    }

    public Task SaveAsync(ScadaProject project, CancellationToken cancellationToken = default)
    {
        Current = project;
        return _repository.SaveAsync(project, _path, cancellationToken);
    }

    private static string ResolvePath(string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(AppContext.BaseDirectory, configuredPath);

    private static ScadaProject CreateDemoProject() =>
        new()
        {
            Name = "Demo Machine",
            MachineId = "DEMO-01",
            Devices =
            [
                new Core.Models.ConnectionConfig
                {
                    Id = "modbus-demo",
                    Name = "Modbus TCP Demo",
                    Protocol = Core.ProtocolType.ModbusTcp,
                    Host = "127.0.0.1",
                    Port = 502,
                    TimeoutMs = 3000,
                    UnitId = 1
                }
            ],
            Tags =
            [
                new TagDefinition
                {
                    Id = "demo.status",
                    Name = "Demo Status",
                    DeviceId = "modbus-demo",
                    Address = "HR:0",
                    DataType = Core.TagDataType.Int16,
                    ScanRateMs = 500,
                    Scale = 1.0,
                    Unit = string.Empty,
                    UploadEnabled = true
                }
            ],
            Mes = new MesConfig
            {
                Enabled = true,
                UploadTestData = true,
                AutoPassStation = true,
                TimeoutMs = 10_000,
                StationCode = "ST05",
                StationCheckUrl = "http://127.0.0.1:8080/api/mes/station/check",
                TestUploadUrl = "http://127.0.0.1:8080/api/mes/test/upload",
                PassStationUrl = "http://127.0.0.1:8080/api/mes/pass",
                Token = "demo-token",
                OperatorId = "OP001",
                EquipmentNo = "DEMO-01"
            },
            Upload = new UploadConfig
            {
                IntervalMs = 1000,
                Http = new HttpUploadSettings { Method = "POST" }
            },
            ActiveProductModelId = "demo-model-a",
            ProductModels =
            [
                new ProductModelConfig
                {
                    Id = "demo-model-a",
                    Name = "示例型号 A",
                    Parameters =
                    [
                        new TestParameterDefinition
                        {
                            Id = "pressure",
                            Name = "系统压力",
                            Unit = "bar",
                            StandardValue = 2.5,
                            LowerLimit = 2.0,
                            UpperLimit = 3.0,
                            LinkedTagId = "test.pressure"
                        },
                        new TestParameterDefinition
                        {
                            Id = "flow",
                            Name = "流量",
                            Unit = "L/min",
                            StandardValue = 120,
                            LowerLimit = 100,
                            UpperLimit = 140,
                            LinkedTagId = "test.flow"
                        }
                    ]
                }
            ]
        };
}
