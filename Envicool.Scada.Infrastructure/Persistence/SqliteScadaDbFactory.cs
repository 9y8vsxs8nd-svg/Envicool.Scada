using Envicool.Scada.Infrastructure.Options;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace Envicool.Scada.Infrastructure.Persistence;

public sealed class SqliteScadaDbFactory : IScadaLocalDbFactory
{
    private readonly string _connectionString;
    private readonly string _databasePath;

    public SqliteScadaDbFactory(IOptions<ScadaDataOptions> data)
    {
        var sqlite = data.Value.Sqlite;
        if (sqlite.Contains("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            var path = sqlite["Data Source=".Length..].Trim();
            _databasePath = Path.IsPathRooted(path)
                ? path
                : Path.Combine(AppContext.BaseDirectory, path);
            var dir = Path.GetDirectoryName(_databasePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            _connectionString = $"Data Source={_databasePath}";
        }
        else
        {
            _databasePath = Path.Combine(AppContext.BaseDirectory, "data", "scada-local.db");
            Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
            _connectionString = $"Data Source={_databasePath}";
        }
    }

    public string DatabasePath => _databasePath;

    public ISqlSugarClient CreateClient() =>
        new SqlSugarClient(new ConnectionConfig
        {
            ConnectionString = _connectionString,
            DbType = DbType.Sqlite,
            IsAutoCloseConnection = true,
            InitKeyType = InitKeyType.Attribute
        });
}
