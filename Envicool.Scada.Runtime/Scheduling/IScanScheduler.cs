namespace Envicool.Scada.Runtime.Scheduling;

public interface IScanScheduler
{
    bool IsRunning { get; }
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
