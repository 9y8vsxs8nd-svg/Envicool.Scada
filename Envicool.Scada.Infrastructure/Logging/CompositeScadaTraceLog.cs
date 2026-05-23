using Envicool.Scada.Core.Logging;

namespace Envicool.Scada.Infrastructure.Logging;

/// <summary>JSONL 文件 + SQLite 双写，便于现场导出与本地查询。</summary>
public sealed class CompositeScadaTraceLog : IScadaTraceLog
{
    private readonly FileScadaTraceLog _fileLog;
    private readonly SqliteScadaTraceLog _sqliteLog;

    public CompositeScadaTraceLog(FileScadaTraceLog fileLog, SqliteScadaTraceLog sqliteLog)
    {
        _fileLog = fileLog;
        _sqliteLog = sqliteLog;
    }

    public string LogDirectory => _fileLog.LogDirectory;

    public void Write(ScadaTraceRecord record)
    {
        _fileLog.Write(record);
        _sqliteLog.Write(record);
    }

    public void System(string action, string message, bool success = true, Exception? exception = null) =>
        _fileLog.System(action, message, success, exception);

    public void Operation(
        string action,
        bool success,
        string? message = null,
        string? barcode = null,
        string? stationCode = null,
        string? result = null,
        string? sessionId = null,
        IDictionary<string, string>? extra = null) =>
        Write(new ScadaTraceRecord
        {
            Category = ScadaLogCategory.Operation,
            Action = action,
            Success = success,
            Message = message,
            Barcode = barcode,
            StationCode = stationCode,
            Result = result,
            SessionId = sessionId,
            Extra = extra is null ? null : new Dictionary<string, string>(extra)
        });

    public void Communication(
        string action,
        string target,
        bool success,
        string? message = null,
        string? deviceId = null,
        long? durationMs = null,
        string? sessionId = null,
        IDictionary<string, string>? extra = null) =>
        Write(new ScadaTraceRecord
        {
            Category = ScadaLogCategory.Communication,
            Action = action,
            Target = target,
            DeviceId = deviceId,
            Success = success,
            Message = message,
            DurationMs = durationMs,
            SessionId = sessionId,
            Extra = extra is null ? null : new Dictionary<string, string>(extra)
        });
}
