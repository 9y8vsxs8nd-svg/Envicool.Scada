namespace Envicool.Scada.Core.Engine;

/// <summary>采集引擎生命周期：启动后周期读点并可选遥测上报。</summary>
public interface IScadaEngine
{
    bool IsRunning { get; }
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
