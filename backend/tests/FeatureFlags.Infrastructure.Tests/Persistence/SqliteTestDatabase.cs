using FeatureFlags.Infrastructure.Persistence;
using FeatureFlags.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace FeatureFlags.Infrastructure.Tests.Persistence;

/// <summary>
/// A real SQLite database living in memory for the duration of one test class instance.
/// A named shared-cache database survives as long as at least one connection is open,
/// so we keep one "anchor" connection alive and let repositories open their own.
/// </summary>
public sealed class SqliteTestDatabase : IAsyncDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _anchor;

    private SqliteTestDatabase(string connectionString)
    {
        ConnectionFactory = new SqliteConnectionFactory(Options.Create(new DatabaseOptions { ConnectionString = connectionString }));
        _anchor = new SqliteConnection(connectionString);
        _anchor.Open();

        Flags = new FeatureFlagRepository(ConnectionFactory);
        Users = new UserRepository(ConnectionFactory);
        Initializer = new DatabaseInitializer(ConnectionFactory, Users, Flags, new Pbkdf2PasswordHasher(iterations: 1_000), new FakeTimeProvider(Now));
    }

    public ISqliteConnectionFactory ConnectionFactory { get; }
    public FeatureFlagRepository Flags { get; }
    public UserRepository Users { get; }
    public DatabaseInitializer Initializer { get; }

    public static async Task<SqliteTestDatabase> CreateAsync(bool withSchema = true)
    {
        var database = new SqliteTestDatabase($"Data Source=tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        if (withSchema)
        {
            await database.Initializer.EnsureSchemaAsync(TestContext.Current.CancellationToken);
        }

        return database;
    }

    public async Task<long> CountAsync(string table)
    {
        await using var connection = await ConnectionFactory.OpenConnectionAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Table name comes from test code, never from input.
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
#pragma warning restore CA2100
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    public async ValueTask DisposeAsync() => await _anchor.DisposeAsync();
}
