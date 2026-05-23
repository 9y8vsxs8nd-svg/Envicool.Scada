using Envicool.Scada.Core.Logging;

namespace Envicool.Scada.Infrastructure.Logging;

public interface IScadaTraceLog
{
    string LogDirectory { get; }

    void Write(ScadaTraceRecord record);

    void System(string action, string message, bool success = true, Exception? exception = null);

    void Operation(
        string action,
        bool success,
        string? message = null,
        string? barcode = null,
        string? stationCode = null,
        string? result = null,
        string? sessionId = null,
        IDictionary<string, string>? extra = null);

    void Communication(
        string action,
        string target,
        bool success,
        string? message = null,
        string? deviceId = null,
        long? durationMs = null,
        string? sessionId = null,
        IDictionary<string, string>? extra = null);
}
