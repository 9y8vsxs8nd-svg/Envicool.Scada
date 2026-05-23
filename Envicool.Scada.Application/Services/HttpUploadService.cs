using Envicool.Scada.Application.Services.Mes;
using Envicool.Scada.Application.Services.Upload;
using Microsoft.Extensions.Logging;

namespace Envicool.Scada.Application.Services;

public sealed class HttpUploadService : IUploadService, IAsyncDisposable
{
    private readonly ITagService _tagService;
    private readonly IProjectStore _projectStore;
    private readonly HttpUploadChannel _http;
    private readonly IMesRuntimeContext _mesRuntime;
    private readonly ILogger<HttpUploadService> _logger;

    private Timer? _timer;

    public HttpUploadService(
        ITagService tagService,
        IProjectStore projectStore,
        HttpUploadChannel http,
        IMesRuntimeContext mesRuntime,
        ILogger<HttpUploadService> logger)
    {
        _tagService = tagService;
        _projectStore = projectStore;
        _http = http;
        _mesRuntime = mesRuntime;
        _logger = logger;
    }

    public bool IsRunning { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (IsRunning)
            return;

        if (_projectStore.Current is null)
            await _projectStore.LoadAsync(cancellationToken);

        var project = _projectStore.Current;
        if (project is null)
            return;

        if (!MesUploadGate.CanStartUpload(project.Mes))
        {
            _logger.LogInformation("MES integration is disabled in project configuration.");
            return;
        }

        if (!project.Mes.EnablePeriodicTelemetry)
        {
            _logger.LogInformation(
                "MES periodic telemetry is disabled; use scan workflow for test upload.");
            return;
        }

        _mesRuntime.ApplyProject(project);
        _http.Configure(project, _mesRuntime);

        if (project.Mes.AutoPassStation)
            _logger.LogInformation("MES auto pass station is enabled (awaiting pass-station API).");

        var interval = TimeSpan.FromMilliseconds(Math.Max(project.Upload.IntervalMs, 200));
        _timer = new Timer(_ => _ = PublishAsync(), null, TimeSpan.Zero, interval);
        IsRunning = true;
        _logger.LogInformation(
            "MES upload started. interval={Interval}ms, station={Station}.",
            project.Upload.IntervalMs,
            _mesRuntime.ResolvedStationCode);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_timer is not null)
        {
            await _timer.DisposeAsync();
            _timer = null;
        }

        IsRunning = false;
        _logger.LogInformation("MES upload stopped.");
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    private async Task PublishAsync()
    {
        var project = _projectStore.Current;
        if (project is null || !project.Mes.Enabled)
            return;

        _mesRuntime.ApplyProject(project);

        if (!MesUploadGate.TryValidateBeforeUpload(project, _mesRuntime, _logger, out _))
            return;

        var tags = MesUploadGate.FilterTagsForUpload(_tagService.Tags, project.Mes);
        if (tags.Count == 0)
            return;

        var payload = UploadPayloadBuilder.Build(
            tags,
            project,
            _mesRuntime.ResolvedStationCode,
            _mesRuntime.Barcode);

        try
        {
            await _http.PostAsync(payload);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MES HTTP upload failed.");
        }
    }
}
