using System.Reflection;
using System.Windows;
using System.Windows.Media;
using Envicool.Scada.App.Options;
using Envicool.Scada.Core.Engine;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetSparkleUpdater;
using NetSparkleUpdater.Enums;
using NetSparkleUpdater.Interfaces;
using NetSparkleUpdater.SignatureVerifiers;
using NetSparkleUpdater.UI.WPF;
using WpfApplication = System.Windows.Application;

namespace Envicool.Scada.App.Updates;

/// <summary>
/// NetSparkle 自动更新：启动检测 → 用户确认 → 下载 → 关闭程序 → 运行安装包 → 重启。
/// </summary>
public sealed class ScadaAppUpdater : IDisposable
{
    private readonly ScadaUpdateOptions _options;
    private readonly IHost _host;
    private readonly IScadaEngine _scadaEngine;
    private readonly ILogger<ScadaAppUpdater> _logger;
    private SparkleUpdater? _sparkle;
    private bool _started;

    public ScadaAppUpdater(
        IOptions<ScadaUpdateOptions> options,
        IHost host,
        IScadaEngine scadaEngine,
        ILogger<ScadaAppUpdater> logger)
    {
        _options = options.Value;
        _host = host;
        _scadaEngine = scadaEngine;
        _logger = logger;
    }

    public bool IsConfigured =>
        _options.Enabled && !string.IsNullOrWhiteSpace(_options.AppCastUrl);

    public void AttachToMainWindow(Window mainWindow)
    {
        if (!IsConfigured)
        {
            _logger.LogInformation("Auto-update disabled or AppCastUrl not configured.");
            return;
        }

        var icon = TryLoadApplicationIcon();
        var uiFactory = icon is null ? new UIFactory() : new UIFactory(icon)
        {
            HideSkipButton = true,
            HideRemindMeLaterButton = true
        };
        uiFactory.ProcessWindowAfterInit = (window, _) => ScadaUpdateUiLocalizer.Apply(window);

        ISignatureVerifier verifier = string.IsNullOrWhiteSpace(_options.PublicKey)
            ? new Ed25519Checker(SecurityMode.Unsafe, string.Empty)
            : new Ed25519Checker(SecurityMode.Strict, _options.PublicKey.Trim());

        _sparkle = new ScadaSparkleUpdater(
            _options.AppCastUrl.Trim(),
            verifier,
            _options.PreserveDirectories,
            _options.PreserveFiles)
        {
            UIFactory = uiFactory,
            RelaunchAfterUpdate = _options.RelaunchAfterUpdate,
            CustomInstallerArguments = IsExePackage()
                ? _options.InstallerArguments ?? string.Empty
                : string.Empty
        };

        _sparkle.CloseApplicationAsync += CloseForUpdateCoreAsync;
        _sparkle.UpdateDetected += (_, e) =>
        {
            _logger.LogInformation(
                "Update detected: {Version} (critical={Critical})",
                e.LatestVersion?.Version,
                e.LatestVersion?.IsCriticalUpdate);
        };
    }

    public async Task StartAsync()
    {
        if (_sparkle is null || _started)
            return;

        _started = true;
        var checkNow = _options.CheckOnStartup;
        var interval = _options.CheckIntervalHours <= 0
            ? TimeSpan.FromDays(3650)
            : TimeSpan.FromHours(_options.CheckIntervalHours);
        await _sparkle.StartLoop(checkNow, checkNow, interval);

        _logger.LogInformation("NetSparkle update loop started. AppCast={Url}", _options.AppCastUrl);
    }

    public async Task CheckForUpdatesAtUserRequestAsync()
    {
        if (_sparkle is null)
        {
            MessageBox.Show(
                "未配置更新服务器地址（ScadaUpdate:AppCastUrl）。",
                "检查更新",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        await _sparkle.CheckForUpdatesAtUserRequest();
    }

    private async Task CloseForUpdateCoreAsync()
    {
        _logger.LogInformation("Closing application for update installation…");

        try
        {
            if (_scadaEngine.IsRunning)
                await _scadaEngine.StopAsync();

            await _host.StopAsync(TimeSpan.FromSeconds(15));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Graceful shutdown before update failed.");
        }

        await WpfApplication.Current.Dispatcher.InvokeAsync(WpfApplication.Current.Shutdown);
    }

    private static ImageSource? TryLoadApplicationIcon()
    {
        try
        {
            var path = Environment.ProcessPath ?? Assembly.GetEntryAssembly()?.Location;
            if (string.IsNullOrEmpty(path))
                return null;

            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            return icon is null ? null : IconUtilities.ToImageSource(icon);
        }
        catch
        {
            return null;
        }
    }

    private bool IsExePackage() =>
        string.Equals(_options.PackageFormat, "Exe", StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _sparkle?.Dispose();
}
