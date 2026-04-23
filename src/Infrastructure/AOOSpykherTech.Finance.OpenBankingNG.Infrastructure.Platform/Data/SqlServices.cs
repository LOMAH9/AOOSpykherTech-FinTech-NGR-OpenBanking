using System.Data;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Data;

public interface ISqlConnectionFactory
{
    Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken);
}

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly SqlOptions _options;

    public SqlConnectionFactory(IOptions<SqlOptions> options)
    {
        _options = options.Value;
    }

    public async Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}

public interface ISqlSchemaMigrator
{
    Task EnsureModuleSchemaAsync(string schemaName, CancellationToken cancellationToken);
}

public sealed class SqlSchemaMigrator : ISqlSchemaMigrator
{
    private readonly ISqlConnectionFactory _factory;

    public SqlSchemaMigrator(ISqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task EnsureModuleSchemaAsync(string schemaName, CancellationToken cancellationToken)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.Text;
        command.CommandText = $"IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = '{schemaName}') EXEC('CREATE SCHEMA [{schemaName}]');";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
