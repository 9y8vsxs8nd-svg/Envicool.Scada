using System.Text.Json;
using Envicool.Scada.Core.Logging;
using Envicool.Scada.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Envicool.Scada.Infrastructure.Logging;

public sealed class FileScadaTraceLog : IScadaTraceLog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IScadaTraceContext _context;
    private readonly ILogger<FileScadaTraceLog> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly string _logDirectory;

    public FileScadaTraceLog(
        IScadaTraceContext context,
        IOptions<ScadaLoggingOptions> options,
        ILogger<FileScadaTraceLog> logger)
    {
        _context = context;
        _logger = logger;
        _logDirectory = Path.IsPathRooted(options.Value.LogDirectory)
            ? options.Value.LogDirectory
            : Path.Combine(AppContext.BaseDirectory, options.Value.LogDirectory);
        Directory.CreateDirectory(_logDirectory);
    }

    public string LogDirectory => _logDirectory;

    public void Write(ScadaTraceRecord record)
    {
        var enriched = Enrich(record);
        var line = JsonSerializer.Serialize(enriched, JsonOptions);

        _lock.Wait();
        try
        {
            var fileName = record.Category switch
            {
                ScadaLogCategory.Operation => $"operation-{DateTime.UtcNow:yyyyMMdd}.jsonl",
                ScadaLogCategory.Communication => $"communication-{DateTime.UtcNow:yyyyMMdd}.jsonl",
                _ => $"system-{DateTime.UtcNow:yyyyMMdd}.jsonl"
            };

            File.AppendAllText(Path.Combine(_logDirectory, fileName), line + Environment.NewLine);
        }
        finally
        {
            _lock.Release();
        }

        LogToMel(enriched);
    }

    public void System(string action, string message, bool success = true, Exception? exception = null) =>
        Write(new ScadaTraceRecord
        {
            Category = ScadaLogCategory.System,
            Action = action,
            Success = success,
            Message = exception is null ? message : $"{message} | {exception.Message}",
            Operator = _context.OperatorId,
            EquipmentNo = _context.EquipmentNo,
            SessionId = _context.SessionId
        });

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
            SessionId = sessionId ?? _context.SessionId,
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
            SessionId = sessionId ?? _context.SessionId,
            Extra = extra is null ? null : new Dictionary<string, string>(extra)
        });

    private ScadaTraceRecord Enrich(ScadaTraceRecord record) =>
        new()
        {
            TimestampUtc = record.TimestampUtc,
            Category = record.Category,
            Action = record.Action,
            Operator = record.Operator ?? _context.OperatorId,
            Barcode = record.Barcode,
            StationCode = record.StationCode,
            EquipmentNo = record.EquipmentNo ?? _context.EquipmentNo,
            Result = record.Result,
            Success = record.Success,
            Message = record.Message,
            DeviceId = record.DeviceId,
            Target = record.Target,
            DurationMs = record.DurationMs,
            SessionId = record.SessionId ?? _context.SessionId,
            Extra = record.Extra
        };

    private void LogToMel(ScadaTraceRecord record)
    {
        const string template =
            "[{Category}] {Action} success={Success} operator={Operator} barcode={Barcode} station={Station} result={Result} msg={Message}";

        var level = record.Success == false ? LogLevel.Warning : LogLevel.Information;
        _logger.Log(
            level,
            template,
            record.Category,
            record.Action,
            record.Success,
            record.Operator,
            record.Barcode,
            record.StationCode,
            record.Result,
            record.Message);
    }
}
