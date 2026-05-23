using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NetSparkleUpdater.UI.WPF;
using NetSparkleUpdater.UI.WPF.ViewModels;

namespace Envicool.Scada.App.Updates;

internal static class ScadaUpdateUiLocalizer
{
    private const string AppDisplayName = "Envicool SCADA";

    public static void Apply(Window window)
    {
        switch (window)
        {
            case UpdateAvailableWindow available:
                LocalizeUpdateAvailable(available);
                break;
            case DownloadProgressWindow progress:
                LocalizeDownloadProgress(progress);
                break;
            case CheckingForUpdatesWindow checking:
                checking.Title = "检查更新";
                break;
            case MessageNotificationWindow message when message.DataContext is MessageNotificationWindowViewModel vm:
                message.Title = string.IsNullOrWhiteSpace(message.Title) ? "软件更新" : message.Title;
                break;
        }
    }

    private static void LocalizeUpdateAvailable(UpdateAvailableWindow window)
    {
        window.Title = "软件更新";

        if (window.DataContext is not UpdateAvailableWindowViewModel vm)
            return;

        var latest = vm.Updates.FirstOrDefault()?.Version ?? "";
        vm.TitleHeaderText = $"发现 {AppDisplayName} 新版本";
        vm.InfoText = string.IsNullOrWhiteSpace(latest)
            ? "有新版本可用。点击【确认更新】将自动下载、安装并重启软件。"
            : $"版本 {latest} 已发布。点击【确认更新】将自动下载、关闭本程序、安装并重启。";

        SetButtonByCommand(window, vm.DownloadInstall, "确认更新");
    }

    private static void LocalizeDownloadProgress(DownloadProgressWindow window)
    {
        window.Title = "正在更新";

        if (window.DataContext is DownloadProgressWindowViewModel vm)
        {
            vm.DownloadingTitle = "正在下载更新包，请稍候…";
            vm.ActionButtonTitle = "确认更新";
        }

        foreach (var button in FindVisualChildren<Button>(window))
            button.Content = button.Content?.ToString() switch
            {
                "Cancel" => "取消",
                _ => button.Content
            };
    }

    private static void SetButtonByCommand(DependencyObject root, System.Windows.Input.ICommand command, string text)
    {
        foreach (var button in FindVisualChildren<Button>(root))
        {
            if (button.Command == command)
                button.Content = text;
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        if (parent is T match)
            yield return match;

        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }
}
