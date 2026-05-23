using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Application.Services;

/// <summary>
/// 运行时点位中心：从 IProjectStore 加载工程到内存 Tag/设备字典；采集结果经 ApplyReadResults 更新并落库。
/// </summary>
public sealed class TagService : ITagService
{
    private readonly ILogger<TagService> _logger;
    private readonly ITagDataStore _dataStore;
    private readonly IProjectStore _projectStore;
    private readonly IScadaTraceContext _traceContext;
    private readonly Dictionary<string, Tag> _tags = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ConnectionConfig> _devices = new(StringComparer.OrdinalIgnoreCase);

    public TagService(
        ILogger<TagService> logger,
        ITagDataStore dataStore,
        IProjectStore projectStore,
        IScadaTraceContext traceContext)
    {
        _logger = logger;
        _dataStore = dataStore;
        _projectStore = projectStore;
        _traceContext = traceContext;
    }

    public IReadOnlyList<Tag> Tags => _tags.Values.ToList();

    public IReadOnlyList<ConnectionConfig> Devices => _devices.Values.ToList();

    public Tag? GetById(string tagId) =>
        _tags.TryGetValue(tagId, out var tag) ? tag : null;

    public ConnectionConfig? GetDevice(string deviceId) =>
        _devices.TryGetValue(deviceId, out var device) ? device : null;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LoadProjectAsync(cancellationToken);
        await _dataStore.InitializeAsync(cancellationToken);
        await _dataStore.SyncMetadataAsync(Devices, Tags, cancellationToken);
    }

    public async Task ReloadProjectAsync(CancellationToken cancellationToken = default)
    {
        await LoadProjectAsync(cancellationToken);
        await _dataStore.SyncMetadataAsync(Devices, Tags, cancellationToken);
    }

    public void ApplyReadResults(IReadOnlyList<ReadResult> results)
    {
        var timestamp = DateTime.UtcNow;
        foreach (var result in results)
        {
            if (!_tags.TryGetValue(result.TagId, out var tag))
                continue;

            // 原始值 × 工程配置的倍率 → 界面/判定用的显示值
            var display = TagValueScaling.ToDisplayValue(result.Value, tag.Scale);
            tag.Update(result.Value, display, result.Quality, timestamp);
            _ = PersistAsync(tag, result, timestamp);
        }
    }

    public Task<bool> WriteAsync(string tagId, object value, CancellationToken cancellationToken = default)
    {
        if (!_tags.TryGetValue(tagId, out var tag))
            return Task.FromResult(false);

        if ((tag.Access & AccessMode.Write) == 0)
            return Task.FromResult(false);

        tag.Update(value, value, TagQuality.Good, DateTime.UtcNow);
        _logger.LogInformation("Tag {TagId} written (memory): {Value}", tagId, value);
        return Task.FromResult(true);
    }

    private async Task LoadProjectAsync(CancellationToken cancellationToken)
    {
        _tags.Clear();
        _devices.Clear();

        var project = await _projectStore.LoadAsync(cancellationToken);
        _traceContext.ApplyProject(
            project.Mes.OperatorId,
            project.Mes.EquipmentNo,
            project.MachineId);
        foreach (var device in project.Devices)
            _devices[device.Id] = device;

        foreach (var definition in project.Tags)
            _tags[definition.Id] = ProjectMapper.ToTag(definition);

        _logger.LogInformation(
            "Project '{Name}' loaded from {Path}. Devices: {DeviceCount}, Tags: {TagCount}.",
            project.Name,
            _projectStore.ResolvedPath,
            _devices.Count,
            _tags.Count);
    }

    private Task PersistAsync(Tag tag, ReadResult result, DateTime timestamp) =>
        _dataStore.PersistSampleAsync(
            tag.Id,
            tag.Name,
            result.Value,
            result.Quality,
            timestamp);
}
