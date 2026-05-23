namespace Envicool.Scada.Infrastructure.Options;

/// <summary>
/// 本机连接配置。SQLite 承担持续采集的实时落库与界面展示；
/// 最终测试结果经 MES WebAPI 写入服务端 SQL Server，客户端不直连 MES 库。
/// </summary>
public sealed class ScadaDataOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>本机 SQLite：周期采集实时值、本地追溯（非 MES 业务库）。</summary>
    public string Sqlite { get; set; } = "Data Source=data/scada-local.db";
}
