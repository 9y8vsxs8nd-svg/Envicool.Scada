using System.Collections.ObjectModel;
using Envicool.Scada.Application.Services;
using Envicool.Scada.Core;
using Envicool.Scada.Core.Engine;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace Envicool.Scada.App.ViewModels;

/// <summary>
/// 工程配置页：一台采集设备、多个采集点位，以及 MES 参数；保存至 scada.project.json。
/// </summary>
public sealed class ProjectConfigViewModel : BindableBase, INavigationAware
{
    private readonly IProjectStore _projectStore;
    private readonly ITagService _tagService;
    private readonly IScadaEngine _scadaEngine;

    private string _projectName = string.Empty;
    private string _pageStatusText = string.Empty;
    private int _uploadIntervalMs = 1000;

    private string _stationCode = string.Empty;
    private string _operatorId = string.Empty;
    private string _equipmentNo = string.Empty;

    private bool _uploadTestData;
    private bool _autoPassStation;
    private int _httpTimeoutMs = 10_000;
    private string _apiUrl = "http://127.0.0.1:8080/api/mes/{stationCode}";
    private string _apiToken = string.Empty;
    private int _testTimeoutSeconds = 60;

    private ProjectConfigDeviceRow _device = ProjectConfigDeviceRow.CreateDefault(1);
    private string _deviceConnectionId = "device";
    private ProjectConfigTagRow? _selectedTag;

    public ProjectConfigViewModel(
        IProjectStore projectStore,
        ITagService tagService,
        IScadaEngine scadaEngine)
    {
        _projectStore = projectStore;
        _tagService = tagService;
        _scadaEngine = scadaEngine;

        Tags = new ObservableCollection<ProjectConfigTagRow>();
        DeviceProtocolChoices = DeviceProtocolCatalog.Choices;
        ParityChoices = ["None", "Odd", "Even", "Mark", "Space"];
        TagDataTypeChoices = Enum.GetNames<TagDataType>();

        SaveCommand = new DelegateCommand(async () => await SaveProjectAsync());
        ReloadCommand = new DelegateCommand(async () => await LoadProjectAsync());
        AddTagCommand = new DelegateCommand(AddTag);
        RemoveTagCommand = new DelegateCommand(RemoveTag, () => SelectedTag is not null)
            .ObservesProperty(() => SelectedTag);
    }

    /// <summary>本工位唯一采集设备（连接参数表单绑定）。</summary>
    public ProjectConfigDeviceRow Device => _device;

    public ObservableCollection<ProjectConfigTagRow> Tags { get; }
    public IReadOnlyList<ProtocolChoice> DeviceProtocolChoices { get; }
    public string[] ParityChoices { get; }
    public string[] TagDataTypeChoices { get; }

    public string ProjectName
    {
        get => _projectName;
        set => SetProperty(ref _projectName, value);
    }

    public string PageStatusText
    {
        get => _pageStatusText;
        private set => SetProperty(ref _pageStatusText, value);
    }

    public string StationCode
    {
        get => _stationCode;
        set => SetProperty(ref _stationCode, value);
    }

    public string OperatorId
    {
        get => _operatorId;
        set => SetProperty(ref _operatorId, value);
    }

    public string EquipmentNo
    {
        get => _equipmentNo;
        set => SetProperty(ref _equipmentNo, value);
    }

    public bool UploadTestData
    {
        get => _uploadTestData;
        set => SetProperty(ref _uploadTestData, value);
    }

    public bool AutoPassStation
    {
        get => _autoPassStation;
        set => SetProperty(ref _autoPassStation, value);
    }

    public int HttpTimeoutMs
    {
        get => _httpTimeoutMs;
        set => SetProperty(ref _httpTimeoutMs, value);
    }

    public string ApiUrl
    {
        get => _apiUrl;
        set => SetProperty(ref _apiUrl, value);
    }

    public string ApiToken
    {
        get => _apiToken;
        set => SetProperty(ref _apiToken, value);
    }

    public int TestTimeoutSeconds
    {
        get => _testTimeoutSeconds;
        set => SetProperty(ref _testTimeoutSeconds, value);
    }

    public ProjectConfigTagRow? SelectedTag
    {
        get => _selectedTag;
        set => SetProperty(ref _selectedTag, value);
    }

    public DelegateCommand SaveCommand { get; }
    public DelegateCommand ReloadCommand { get; }
    public DelegateCommand AddTagCommand { get; }
    public DelegateCommand RemoveTagCommand { get; }

    public bool IsNavigationTarget(NavigationContext navigationContext) => true;

    public void OnNavigatedFrom(NavigationContext navigationContext) { }

    public async void OnNavigatedTo(NavigationContext navigationContext) =>
        await LoadProjectAsync();

    private async Task LoadProjectAsync()
    {
        var project = _projectStore.Current ?? await _projectStore.LoadAsync();
        ProjectName = project.Name;
        _uploadIntervalMs = project.Upload.IntervalMs;
        LoadMesSettings(project);
        LoadDevice(project);

        Tags.Clear();
        foreach (var tag in project.Tags)
            Tags.Add(ProjectConfigTagRow.From(tag));

        EnsureSelectedTag();

        PageStatusText = $"已加载: {_projectStore.ResolvedPath}";
    }

    private void LoadDevice(ScadaProject project)
    {
        var config = project.Devices.FirstOrDefault();
        _deviceConnectionId = ResolveDeviceConnectionId(config, project);
        _device = config is not null
            ? ProjectConfigDeviceRow.From(config)
            : ProjectConfigDeviceRow.CreateDefault(1);
        RaisePropertyChanged(nameof(Device));
    }

    private static string ResolveDeviceConnectionId(ConnectionConfig? config, ScadaProject project)
    {
        if (!string.IsNullOrWhiteSpace(config?.Id))
            return config.Id.Trim();

        var fromTag = project.Tags
            .Select(t => t.DeviceId)
            .FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));
        if (!string.IsNullOrWhiteSpace(fromTag))
            return fromTag.Trim();

        return "device";
    }

    private async Task SaveProjectAsync()
    {
        var project = BuildProject();
        await _projectStore.SaveAsync(project);
        await _tagService.ReloadProjectAsync();

        PageStatusText = _scadaEngine.IsRunning
            ? "已保存。请在监视页断开并重新连接设备，使采集配置完全生效。"
            : $"已保存到 {_projectStore.ResolvedPath}";
    }

    private ScadaProject BuildProject()
    {
        var existing = _projectStore.Current;
        return new()
        {
            Name = ProjectName,
            MachineId = ResolvePersistedMachineId(existing),
            Devices = [_device.ToConnectionConfig(_deviceConnectionId)],
            Tags = Tags.Select(t => t.ToDefinition(_deviceConnectionId)).ToList(),
            Mes = BuildMesConfig(),
            Upload = new UploadConfig
            {
                IntervalMs = Math.Max(_uploadIntervalMs, 200),
                Http = new HttpUploadSettings { Method = "POST" }
            },
            ActiveProductModelId = existing?.ActiveProductModelId ?? string.Empty,
            ProductModels = existing?.ProductModels ?? []
        };
    }

    private void LoadMesSettings(ScadaProject project)
    {
        var mes = project.Mes;
        ApiUrl = mes.ApiUrl;
        ApiToken = mes.Token;
        UploadTestData = mes.UploadTestData;
        AutoPassStation = mes.AutoPassStation;
        HttpTimeoutMs = mes.TimeoutMs > 0 ? mes.TimeoutMs : 10_000;
        StationCode = mes.StationCode;
        TestTimeoutSeconds = mes.TestTimeoutSeconds > 0 ? mes.TestTimeoutSeconds : 60;
        OperatorId = mes.OperatorId;
        EquipmentNo = string.IsNullOrWhiteSpace(mes.EquipmentNo)
            ? (string.IsNullOrWhiteSpace(mes.StationCode) ? project.Name : mes.StationCode)
            : mes.EquipmentNo;
    }

    private string ResolvePersistedMachineId(ScadaProject? existing)
    {
        if (!string.IsNullOrWhiteSpace(EquipmentNo))
            return EquipmentNo.Trim();

        if (!string.IsNullOrWhiteSpace(StationCode))
            return StationCode.Trim();

        if (!string.IsNullOrWhiteSpace(existing?.MachineId))
            return existing.MachineId.Trim();

        return string.IsNullOrWhiteSpace(ProjectName) ? "DEFAULT" : ProjectName.Trim();
    }

    private MesConfig BuildMesConfig()
    {
        var existing = _projectStore.Current?.Mes;
        return new()
        {
            Enabled = true,
            UploadTestData = UploadTestData,
            AutoPassStation = AutoPassStation,
            OnlyQualifiedData = existing?.OnlyQualifiedData ?? true,
            EnablePeriodicTelemetry = existing?.EnablePeriodicTelemetry ?? false,
            TimeoutMs = Math.Clamp(HttpTimeoutMs, 1000, 120_000),
            ApiUrl = ApiUrl,
            Token = ApiToken,
            StationCode = StationCode,
            TestTimeoutSeconds = Math.Clamp(TestTimeoutSeconds, 10, 3600),
            OperatorId = OperatorId,
            EquipmentNo = string.IsNullOrWhiteSpace(EquipmentNo) ? StationCode : EquipmentNo
        };
    }

    private void AddTag()
    {
        var index = Tags.Count + 1;
        var row = new ProjectConfigTagRow
        {
            Id = $"tag.{index}",
            Name = $"点位 {index}",
            Address = "HR:0",
            DataType = TagDataType.Int16.ToString(),
            ScanRateMs = 500,
            Scale = 1.0,
            Unit = string.Empty
        };
        Tags.Add(row);
        SelectedTag = row;
    }

    private void RemoveTag()
    {
        if (SelectedTag is null)
            return;
        Tags.Remove(SelectedTag);
        EnsureSelectedTag();
    }

    private void EnsureSelectedTag()
    {
        if (Tags.Count == 0)
        {
            SelectedTag = null;
            return;
        }

        if (SelectedTag is null || !Tags.Contains(SelectedTag))
            SelectedTag = Tags[0];
    }
}
