using System.Windows;
using Envicool.Scada.App.Options;
using Envicool.Scada.App.Updates;
using Envicool.Scada.App.ViewModels;
using Envicool.Scada.App.Views;
using Envicool.Scada.Application.Services;
using Envicool.Scada.Application.Services.Mes;
using Envicool.Scada.Core.Engine;
using Envicool.Scada.Infrastructure.DependencyInjection;
using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Runtime.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Navigation.Regions;

namespace Envicool.Scada.App;

/// <summary>
/// 启动顺序：构建 IHost（Infrastructure → Runtime → Application）→ 桥接到 Prism → Shell → 默认 MonitorView。
/// </summary>
public partial class App : PrismApplication
{
    private IHost? _host;

    protected override Window CreateShell() => Container.Resolve<ShellView>();

    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(static (_, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                services.Configure<ScadaUpdateOptions>(context.Configuration.GetSection(ScadaUpdateOptions.SectionName));
                services.AddSingleton<ScadaAppUpdater>();
                services.AddScadaSerilog(context.Configuration);
                services.AddScadaInfrastructure(context.Configuration);
                services.AddScadaRuntime(context.Configuration);
            })
            .Build();

        containerRegistry.RegisterInstance(_host);
        RegisterFromHost<ITagService>(containerRegistry);
        RegisterFromHost<IScadaEngine>(containerRegistry);
        RegisterFromHost<IProjectStore>(containerRegistry);
        RegisterFromHost<IMesWorkflowService>(containerRegistry);
        RegisterFromHost<IScadaTraceLog>(containerRegistry);
        RegisterFromHost<ScadaAppUpdater>(containerRegistry);

        containerRegistry.RegisterForNavigation<MonitorView, MonitorViewModel>();
        containerRegistry.RegisterForNavigation<ProjectConfigView, ProjectConfigViewModel>();
    }

    protected override async void OnInitialized()
    {
        base.OnInitialized();

        await _host!.StartAsync();

        var regionManager = Container.Resolve<IRegionManager>();
        regionManager.RegisterViewWithRegion(RegionNames.MainRegion, typeof(MonitorView));

        if (MainWindow is not null)
        {
            var updater = Container.Resolve<ScadaAppUpdater>();
            updater.AttachToMainWindow(MainWindow);
            await updater.StartAsync();
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private void RegisterFromHost<T>(IContainerRegistry containerRegistry) where T : class =>
        containerRegistry.RegisterSingleton<T>(_ => _host!.Services.GetRequiredService<T>());
}
