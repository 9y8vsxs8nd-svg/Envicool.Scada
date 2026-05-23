using Envicool.Scada.Core;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;

namespace Envicool.Scada.Application.Services;

/// <summary>将工程 JSON 中的 TagDefinition 转为运行时 Tag 模型。</summary>
internal static class ProjectMapper
{
    public static Tag ToTag(TagDefinition definition)
    {
        var tag = new Tag
        {
            Id = definition.Id,
            Name = definition.Name,
            DeviceId = definition.DeviceId,
            Address = definition.Address,
            DataType = definition.DataType,
            ScanRate = TimeSpan.FromMilliseconds(Math.Max(definition.ScanRateMs, 50)),
            Access = definition.Access,
            UploadEnabled = definition.UploadEnabled,
            Scale = definition.Scale > 0 ? definition.Scale : 1.0,
            Unit = definition.Unit ?? string.Empty
        };
        tag.Update(null, null, TagQuality.NotConnected, DateTime.UtcNow);
        return tag;
    }
}
