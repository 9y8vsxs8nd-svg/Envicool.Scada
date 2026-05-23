using Envicool.Scada.Core;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Entities;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Envicool.Scada.Infrastructure.Persistence;

/// <summary>
/// 持续采集落库：每个点位每次读回更新 tag_realtime，支撑本地实时显示。
/// </summary>
public sealed class TagDataStore : ITagDataStore
{
    private readonly IScadaLocalDbFactory _dbFactory;
    private readonly LocalDbInitializer _dbInitializer;
    private readonly ILogger<TagDataStore> _logger;

    public TagDataStore(
        IScadaLocalDbFactory dbFactory,
        LocalDbInitializer dbInitializer,
        ILogger<TagDataStore> logger)
    {
        _dbFactory = dbFactory;
        _dbInitializer = dbInitializer;
        _logger = logger;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _dbInitializer.Initialize();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQLite init skipped (database unavailable).");
        }

        return Task.CompletedTask;
    }

    public async Task SyncMetadataAsync(
        IReadOnlyList<Core.Models.ConnectionConfig> devices,
        IReadOnlyList<Tag> tags,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var db = _dbFactory.CreateClient();
            var deviceRows = devices.Select(d => new ScadaDeviceEntity
            {
                Id = d.Id,
                Name = d.Name,
                Protocol = d.Protocol.ToString(),
                Host = d.Host,
                Port = d.Port,
                UpdatedAt = DateTime.UtcNow
            }).ToList();

            var tagRows = tags.Select(t => new ScadaTagEntity
            {
                Id = t.Id,
                Name = t.Name,
                DeviceId = t.DeviceId,
                Address = t.Address,
                DataType = t.DataType.ToString(),
                ScanRateMs = (int)t.ScanRate.TotalMilliseconds
            }).ToList();

            await db.Storageable(deviceRows).ExecuteCommandAsync();
            await db.Storageable(tagRows).ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Metadata sync to SQLite failed.");
        }
    }

    public async Task PersistSampleAsync(
        string tagId,
        string tagName,
        object? value,
        TagQuality quality,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default)
    {
        var numeric = ToNumeric(value);

        try
        {
            using var db = _dbFactory.CreateClient();
            await db.Storageable(new TagRealtimeEntity
            {
                TagId = tagId,
                TagName = tagName,
                ValueText = value?.ToString(),
                NumericValue = numeric,
                Quality = quality.ToString(),
                TimestampUtc = timestampUtc,
                UpdatedAt = DateTime.UtcNow
            }).ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Realtime upsert failed for {TagId}.", tagId);
        }
    }

    private static double? ToNumeric(object? value) =>
        value switch
        {
            null => null,
            bool b => b ? 1 : 0,
            byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal
                => Convert.ToDouble(value),
            _ => double.TryParse(value.ToString(), out var n) ? n : null
        };
}
