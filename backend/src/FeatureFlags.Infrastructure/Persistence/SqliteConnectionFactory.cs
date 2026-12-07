using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace FeatureFlags.Infrastructure.Persistence;

public interface ISqliteConnectionFactory
{
    Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Hands out a new, open connection per operation. Microsoft.Data.Sqlite pools connections
/// internally, so this is cheap and keeps repositories free of shared mutable state.
/// </summary>
public sealed class SqliteConnectionFactory(IOptions<DatabaseOptions> options) : ISqliteConnectionFactory
{
    private readonly string _connectionString = options.Value.ConnectionString;

    public async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
