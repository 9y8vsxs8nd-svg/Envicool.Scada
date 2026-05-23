using Envicool.Scada.Core.Mes;

namespace Envicool.Scada.Application.Services.Mes;

/// <summary>
/// MES 过站：扫条码 → 工站检查 → 测试 → 上传数据(成功) → 自动过站。
/// </summary>
public interface IMesWorkflowService
{
    MesWorkflowState State { get; }

    string StatusMessage { get; }

    string? CurrentBarcode { get; }

    bool CanScanBarcode { get; }

    bool CanRetryPassStation { get; }

    bool CanForcePassStation { get; }

    /// <summary>测试倒计时剩余秒数；非测试中为 0。</summary>
    int TestCountdownSeconds { get; }

    /// <summary>当前测试配置的总超时秒数。</summary>
    int TestTimeoutTotalSeconds { get; }

    event EventHandler? Changed;

    Task<bool> ScanBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    Task<bool> CompleteTestAsync(TestOutcome outcome, CancellationToken cancellationToken = default);

    Task<bool> RetryPassStationAsync(CancellationToken cancellationToken = default);

    Task<bool> ForcePassStationAsync(string? reason = null, CancellationToken cancellationToken = default);

    void Reset();
}
