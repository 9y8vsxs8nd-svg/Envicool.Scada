using Envicool.Scada.Core;
using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Infrastructure.Persistence;

/// <summary>
/// 采集侧持久化：每次扫描更新点位时写入 SQLite，供本地监视与追溯。
/// 不向 MES/SQL Server 推送过程数据（最终测试结果由 MES 过站流程单次 API 上传）。
/// </summary>
public interface ITagDataStore
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task SyncMetadataAsync(
        IReadOnlyList<Core.Models.ConnectionConfig> devices,
        IReadOnlyList<Tag> tags,
        CancellationToken cancellationToken = default);
    Task PersistSampleAsync(
        string tagId,
        string tagName,
        object? value,
        TagQuality quality,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default);
}
