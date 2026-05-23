using Envicool.Scada.Application.Services;
using Envicool.Scada.Application.Services.Mes;
using Envicool.Scada.Application.Services.Upload;
using Envicool.Scada.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;

namespace Envicool.Scada.Application.DependencyInjection;

/// <summary>注册工程存储、点位服务、MES 流程与 HTTP 上报通道。</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddScadaApplication(this IServiceCollection services)
    {
        services.AddSingleton<IProjectStore, FileProjectStore>();
        services.AddSingleton<ITagService, TagService>();
        services.AddSingleton<IMesRuntimeContext, MesRuntimeContext>();
        services.AddSingleton<MesApiClient>();
        services.AddSingleton<IMesWorkflowService, MesWorkflowService>();
        services.AddSingleton<HttpUploadChannel>();
        services.AddSingleton<IUploadService, HttpUploadService>();
        return services;
    }

    public static IServiceCollection AddScadaApplication(
        this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        services.Configure<ScadaProjectOptions>(configuration.GetSection(ScadaProjectOptions.SectionName));
        return services.AddScadaApplication();
    }
}
