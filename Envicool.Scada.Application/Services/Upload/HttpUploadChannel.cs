using System.Net.Http.Headers;
using System.Text;
using Envicool.Scada.Application.Services.Mes;
using Envicool.Scada.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Application.Services.Upload;

public sealed class HttpUploadChannel
{
    private readonly ILogger _logger;
    private HttpClient? _httpClient;
    private string _url = string.Empty;
    private HttpMethod _method = HttpMethod.Post;

    public HttpUploadChannel(ILogger<HttpUploadChannel> logger) => _logger = logger;

    public void Configure(ScadaProject project, IMesRuntimeContext runtime)
    {
        var mes = project.Mes;
        var upload = project.Upload;

        _url = (mes.ApiUrl ?? string.Empty)
            .Replace("{machineId}", project.MachineId, StringComparison.OrdinalIgnoreCase)
            .Replace("{stationCode}", runtime.ResolvedStationCode, StringComparison.OrdinalIgnoreCase);

        _method = string.Equals(upload.Http.Method, "PUT", StringComparison.OrdinalIgnoreCase)
            ? HttpMethod.Put
            : HttpMethod.Post;

        _httpClient?.Dispose();
        var timeoutMs = Math.Clamp(mes.TimeoutMs, 1000, 120_000);
        _httpClient = new HttpClient { Timeout = TimeSpan.FromMilliseconds(timeoutMs) };

        _httpClient.DefaultRequestHeaders.Clear();
        foreach (var header in upload.Http.Headers)
        {
            if (string.Equals(header.Key, "Content-Type", StringComparison.OrdinalIgnoreCase))
                continue;
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (!string.IsNullOrWhiteSpace(mes.Token))
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", mes.Token.Trim());

        _logger.LogInformation(
            "MES HTTP configured: {Method} {Url}, timeout={Timeout}ms, station={Station}.",
            _method,
            _url,
            timeoutMs,
            runtime.ResolvedStationCode);
    }

    public async Task PostAsync(string payloadJson, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_url) || _httpClient is null)
            return;

        using var content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(_method, _url) { Content = content };
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "MES HTTP upload failed: {StatusCode} {Reason}.",
                (int)response.StatusCode,
                response.ReasonPhrase);
        }
    }
}
