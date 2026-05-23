using System.Windows;

namespace Envicool.Scada.App.Views;

public partial class ShellView : Window
{
    public ShellView()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
