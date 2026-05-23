using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Envicool.Scada.Infrastructure.Logging;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Application.Services.Mes;

public sealed class MesApiClient
{
    private readonly ILogger<MesApiClient> _logger;
    private readonly IScadaTraceLog _trace;

    public MesApiClient(ILogger<MesApiClient> logger, IScadaTraceLog trace)
    {
        _logger = logger;
        _trace = trace;
    }

    public Task<(bool Success, string Message)> PostJsonAsync(
        string url,
        MesConfig mes,
        object body,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync(url, mes, JsonSerializer.Serialize(body), cancellationToken);

    public async Task<(bool Success, string Message)> PostJsonAsync(
        string url,
        MesConfig mes,
        string json,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
            return (false, "MES URL is empty.");

        var sw = Stopwatch.StartNew();
        using var client = CreateClient(mes);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(url, content, cancellationToken);
        sw.Stop();

        if (response.IsSuccessStatusCode)
        {
            _trace.Communication(
                "MesHttpPost",
                url,
                true,
                $"HTTP {(int)response.StatusCode}",
                durationMs: sw.ElapsedMilliseconds);
            return (true, $"HTTP {(int)response.StatusCode}");
        }

        var reason = $"{(int)response.StatusCode} {response.ReasonPhrase}";
        _trace.Communication("MesHttpPost", url, false, reason, durationMs: sw.ElapsedMilliseconds);
        _logger.LogWarning("MES request failed: {Url} -> {Reason}", url, reason);
        return (false, reason);
    }

    private static HttpClient CreateClient(MesConfig mes)
    {
        var timeoutMs = Math.Clamp(mes.TimeoutMs, 1000, 120_000);
        var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(timeoutMs) };
        if (!string.IsNullOrWhiteSpace(mes.Token))
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", mes.Token.Trim());
        }

        return client;
    }
}
