using FeatureFlags.Application.Abstractions;

namespace FeatureFlags.Infrastructure.Persistence;

/// <summary>
/// Creates the schema (idempotently) and seeds demo data into an empty database.
/// </summary>
public sealed class DatabaseInitializer(
    ISqliteConnectionFactory connectionFactory,
    IUserRepository users,
    IFeatureFlagRepository flags,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public const string DemoUsername = "demo";
    public const string DemoPassword = "Demo1234!";

    private readonly ISqliteConnectionFactory _connectionFactory = connectionFactory;
    private readonly IUserRepository _users = users;
    private readonly IFeatureFlagRepository _flags = flags;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly TimeProvider _timeProvider = timeProvider;

    public Task EnsureSchemaAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task SeedAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
