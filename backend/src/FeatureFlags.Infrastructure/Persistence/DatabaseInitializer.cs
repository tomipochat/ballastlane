using FeatureFlags.Application.Abstractions;
using FeatureFlags.Domain.Flags;
using FeatureFlags.Domain.Users;

namespace FeatureFlags.Infrastructure.Persistence;

/// <summary>
/// Creates the schema (idempotently) and seeds demo data into an empty database.
/// </summary>
/// <remarks>
/// A real system would use versioned migrations (e.g. DbUp). For a single-schema demo,
/// <c>CREATE ... IF NOT EXISTS</c> keeps startup self-contained with zero setup for reviewers.
/// </remarks>
public sealed class DatabaseInitializer(
    ISqliteConnectionFactory connectionFactory,
    IUserRepository users,
    IFeatureFlagRepository flags,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public const string DemoUsername = "demo";
    public const string DemoPassword = "Demo1234!";

    private const string Schema =
        """
        CREATE TABLE IF NOT EXISTS Users (
            Id           TEXT NOT NULL PRIMARY KEY,
            Username     TEXT NOT NULL COLLATE NOCASE UNIQUE,
            Email        TEXT NOT NULL COLLATE NOCASE UNIQUE,
            PasswordHash TEXT NOT NULL,
            CreatedAt    TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS FeatureFlags (
            Id                TEXT    NOT NULL PRIMARY KEY,
            Key               TEXT    NOT NULL,
            Name              TEXT    NOT NULL,
            Description       TEXT    NULL,
            Environment       TEXT    NOT NULL CHECK (Environment IN ('Development', 'Staging', 'Production')),
            IsEnabled         INTEGER NOT NULL CHECK (IsEnabled IN (0, 1)),
            RolloutPercentage INTEGER NOT NULL CHECK (RolloutPercentage BETWEEN 0 AND 100),
            CreatedAt         TEXT    NOT NULL,
            UpdatedAt         TEXT    NOT NULL
        );

        CREATE UNIQUE INDEX IF NOT EXISTS UX_FeatureFlags_Key_Environment ON FeatureFlags (Key, Environment);
        """;

    public async Task EnsureSchemaAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(Schema);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        if (!await users.UsernameExistsAsync(DemoUsername, cancellationToken).ConfigureAwait(false))
        {
            var demo = new User(Guid.CreateVersion7(now), DemoUsername, "demo@featureflags.dev", passwordHasher.Hash(DemoPassword), now);
            await users.AddAsync(demo, cancellationToken).ConfigureAwait(false);
        }

        if ((await flags.ListAsync(null, null, cancellationToken).ConfigureAwait(false)).Count > 0)
        {
            return;
        }

        foreach (var flag in SampleFlags(now))
        {
            await flags.AddAsync(flag, cancellationToken).ConfigureAwait(false);
        }
    }

    private static IEnumerable<FeatureFlag> SampleFlags(DateTimeOffset now)
    {
        FeatureFlag Flag(string key, string name, string description, FlagEnvironment environment, bool enabled, int rollout, int daysAgo) =>
            new(Guid.CreateVersion7(now), key, name, description, environment, enabled, rollout, now.AddDays(-daysAgo), now.AddDays(-daysAgo));

        const string checkout = "Single-page checkout with saved payment methods.";
        yield return Flag("new-checkout", "New checkout", checkout, FlagEnvironment.Development, true, 100, 30);
        yield return Flag("new-checkout", "New checkout", checkout, FlagEnvironment.Staging, true, 100, 21);
        yield return Flag("new-checkout", "New checkout", checkout, FlagEnvironment.Production, true, 25, 7);

        const string darkMode = "Dark theme across the web app.";
        yield return Flag("dark-mode", "Dark mode", darkMode, FlagEnvironment.Development, true, 100, 60);
        yield return Flag("dark-mode", "Dark mode", darkMode, FlagEnvironment.Staging, true, 100, 45);
        yield return Flag("dark-mode", "Dark mode", darkMode, FlagEnvironment.Production, true, 100, 30);

        const string assistant = "LLM-powered natural language search for the docs portal.";
        yield return Flag("ai-search-assistant", "AI search assistant", assistant, FlagEnvironment.Development, true, 100, 5);
        yield return Flag("ai-search-assistant", "AI search assistant", assistant, FlagEnvironment.Staging, false, 0, 2);

        yield return Flag("realtime-notifications", "Realtime notifications", "Push updates over WebSockets instead of polling.",
            FlagEnvironment.Staging, true, 50, 10);

        yield return Flag("legacy-reports", "Legacy reports", "Old reporting module kept as a kill switch during migration.",
            FlagEnvironment.Production, false, 0, 90);
    }
}
