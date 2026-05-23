namespace Envicool.Scada.App.ViewModels;

public sealed class MonitorTestItemRow
{
    public string TestItem { get; init; } = string.Empty;
    public string MeasuredValue { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public string Result { get; init; } = string.Empty;
}

public sealed class MonitorHistoryRow
{
    public string ProductCode { get; init; } = string.Empty;
    public string TestResult { get; init; } = string.Empty;
    public string Time { get; init; } = string.Empty;
}
