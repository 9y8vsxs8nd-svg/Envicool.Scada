using System.Reflection;
using System.Windows.Threading;
using Envicool.Scada.App.Updates;
using Envicool.Scada.App.Views;
using Envicool.Scada.Application.Services.Mes;

namespace Envicool.Scada.App.ViewModels;

public sealed class ShellViewModel : BindableBase, IDisposable
{
    private readonly IRegionManager _regionManager;
    private readonly ScadaAppUpdater _appUpdater;
    private readonly IMesWorkflowService _mesWorkflow;
    private readonly DispatcherTimer _clockTimer;
    private string _title = "Envicool SCADA";
    private string _currentTimeText = string.Empty;
    private string _versionText = string.Empty;

    public ShellViewModel(IRegionManager regionManager,ScadaAppUpdater appUpdater,IMesWorkflowService mesWorkflow)
    {
        _regionManager = regionManager;
        _appUpdater = appUpdater;
        _mesWorkflow = mesWorkflow;
        VersionText = FormatVersion(GetAppVersion());
        RefreshClock();
        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += OnClockTick;
        _clockTimer.Start();

        NavigateMonitorCommand = new DelegateCommand(() => Navigate(nameof(MonitorView)));
        NavigateConfigCommand = new DelegateCommand(() => Navigate(nameof(ProjectConfigView)));
        ResetWorkflowCommand = new DelegateCommand(_mesWorkflow.Reset);
        CheckUpdateCommand = new DelegateCommand(async () => await _appUpdater.CheckForUpdatesAtUserRequestAsync());
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string CurrentTimeText
    {
        get => _currentTimeText;
        private set => SetProperty(ref _currentTimeText, value);
    }

    public string VersionText
    {
        get => _versionText;
        private set => SetProperty(ref _versionText, value);
    }

    public DelegateCommand NavigateMonitorCommand { get; }
    public DelegateCommand NavigateConfigCommand { get; }
    public DelegateCommand ResetWorkflowCommand { get; }
    public DelegateCommand CheckUpdateCommand { get; }

    public void Dispose() => _clockTimer.Stop();

    private void OnClockTick(object? sender, EventArgs e) => RefreshClock();

    private void RefreshClock() =>
        CurrentTimeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    private static string GetAppVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            return informational.Trim();
        }

        return assembly.GetName().Version?.ToString() ?? "1.0.0";
    }

    private static string FormatVersion(string version) =>
        version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? version : $"v{version}";

    private void Navigate(string viewName) =>
        _regionManager.RequestNavigate(RegionNames.MainRegion, viewName);
}
