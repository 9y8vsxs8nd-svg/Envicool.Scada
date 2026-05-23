using SqlSugar;

namespace Envicool.Scada.Infrastructure.Persistence;

/// <summary>本机 SQLite 数据库工厂（默认持久化）。</summary>
public interface IScadaLocalDbFactory
{
    ISqlSugarClient CreateClient();

    string DatabasePath { get; }
}
