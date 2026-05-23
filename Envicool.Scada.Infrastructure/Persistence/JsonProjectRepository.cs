using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
namespace Envicool.Scada.Infrastructure.Persistence;

/// <summary>
/// scada.project.json 序列化；加载时过滤已废弃协议（MQTT/OPC/S7）设备项。
/// </summary>
public sealed class JsonProjectRepository : IProjectRepository
{
    private static readonly HashSet<string> RetiredProtocols = new(StringComparer.OrdinalIgnoreCase)
    {
        "mqtt",
        "opcUa",
        "opcua",
        "s7"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public async Task<ScadaProject?> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
            return null;

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        json = RemoveRetiredProtocolEntries(json);
        return JsonSerializer.Deserialize<ScadaProject>(json, JsonOptions);
    }

    private static string RemoveRetiredProtocolEntries(string json)
    {
        var root = JsonNode.Parse(json) as JsonObject;
        if (root is null)
            return json;

        if (root["devices"] is JsonArray devices)
        {
            for (var i = devices.Count - 1; i >= 0; i--)
            {
                if (devices[i] is JsonObject obj && IsRetiredProtocol(obj["protocol"]?.GetValue<string>()))
                    devices.RemoveAt(i);
            }
        }

        return root.ToJsonString(JsonOptions);
    }

    private static bool IsRetiredProtocol(string? protocol) =>
        !string.IsNullOrWhiteSpace(protocol) && RetiredProtocols.Contains(protocol);

    public async Task SaveAsync(ScadaProject project, string path, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, project, JsonOptions, cancellationToken);
    }
}
