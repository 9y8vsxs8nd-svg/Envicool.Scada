using Envicool.Scada.Core.Logging;
using Envicool.Scada.Infrastructure.Entities;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Infrastructure.Logging;

/// <summary>将操作日志与设备/通信日志写入 SQLite。</summary>
public sealed class SqliteScadaTraceLog
{
    private readonly IScadaLocalDbFactory _factory;
    private readonly IScadaTraceContext _context;
    private readonly ILogger<SqliteScadaTraceLog> _logger;

    public SqliteScadaTraceLog(
        IScadaLocalDbFactory factory,
        IScadaTraceContext context,
        ILogger<SqliteScadaTraceLog> logger)
    {
        _factory = factory;
        _context = context;
        _logger = logger;
    }

    public void Write(ScadaTraceRecord record)
    {
        if (record.Category is not (ScadaLogCategory.Operation or ScadaLogCategory.Communication))
            return;

        try
        {
            using var db = _factory.CreateClient();
            var ts = record.TimestampUtc == default ? DateTime.UtcNow : record.TimestampUtc;

            if (record.Category == ScadaLogCategory.Operation)
            {
                db.Insertable(new OperationLogEntity
                {
                    TimestampUtc = ts,
                    Action = record.Action,
                    Operator = record.Operator ?? _context.OperatorId,
                    Barcode = record.Barcode,
                    StationCode = record.StationCode,
                    EquipmentNo = record.EquipmentNo ?? _context.EquipmentNo,
                    Result = record.Result,
                    Success = record.Success ?? true,
                    SessionId = record.SessionId ?? _context.SessionId,
                    Message = record.Message
                }).ExecuteCommand();
            }
            else
            {
                db.Insertable(new CommunicationLogEntity
                {
                    TimestampUtc = ts,
                    Action = record.Action,
                    Target = record.Target,
                    DeviceId = record.DeviceId,
                    Success = record.Success ?? true,
                    DurationMs = record.DurationMs,
                    SessionId = record.SessionId ?? _context.SessionId,
                    Message = record.Message
                }).ExecuteCommand();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "SQLite trace log write failed.");
        }
    }
}
