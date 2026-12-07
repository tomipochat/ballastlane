using FeatureFlags.Application.Abstractions;
using FeatureFlags.Domain.Flags;
using Microsoft.Data.Sqlite;

namespace FeatureFlags.Infrastructure.Persistence;

/// <summary>
/// Plain ADO.NET over SQLite. Every value is passed as a parameter, never concatenated.
/// </summary>
public sealed class FeatureFlagRepository(ISqliteConnectionFactory connectionFactory) : IFeatureFlagRepository
{
    private const string SelectColumns =
        "SELECT Id, Key, Name, Description, Environment, IsEnabled, RolloutPercentage, CreatedAt, UpdatedAt FROM FeatureFlags";

    // Development < Staging < Production, i.e. promotion order rather than alphabetical.
    private const string OrderBy =
        " ORDER BY Key, CASE Environment WHEN 'Development' THEN 0 WHEN 'Staging' THEN 1 ELSE 2 END";

    public async Task<IReadOnlyList<FeatureFlag>> ListAsync(FlagEnvironment? environment, string? search, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(
            SelectColumns
            + " WHERE (@environment IS NULL OR Environment = @environment)"
            + @" AND (@search IS NULL OR Key LIKE @search ESCAPE '\' OR Name LIKE @search ESCAPE '\')"
            + OrderBy)
            .With("@environment", environment?.ToString())
            .With("@search", search is null ? null : $"%{EscapeLike(search)}%");

        return await ReadAllAsync(command, cancellationToken).ConfigureAwait(false);
    }

    public async Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(SelectColumns + " WHERE Id = @id")
            .With("@id", id.ToDb());

        return (await ReadAllAsync(command, cancellationToken).ConfigureAwait(false)).SingleOrDefault();
    }

    public async Task<FeatureFlag?> GetByKeyAsync(string key, FlagEnvironment environment, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(SelectColumns + " WHERE Key = @key AND Environment = @environment")
            .With("@key", key)
            .With("@environment", environment.ToString());

        return (await ReadAllAsync(command, cancellationToken).ConfigureAwait(false)).SingleOrDefault();
    }

    public async Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(flag);

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(
            """
            INSERT INTO FeatureFlags (Id, Key, Name, Description, Environment, IsEnabled, RolloutPercentage, CreatedAt, UpdatedAt)
            VALUES (@id, @key, @name, @description, @environment, @isEnabled, @rollout, @createdAt, @updatedAt)
            """)
            .With("@id", flag.Id.ToDb())
            .With("@key", flag.Key)
            .With("@environment", flag.Environment.ToString())
            .With("@createdAt", flag.CreatedAt.ToDb());
        AddMutableValues(command, flag);

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAsync(FeatureFlag flag, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(flag);

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(
            """
            UPDATE FeatureFlags
            SET Name = @name, Description = @description, IsEnabled = @isEnabled,
                RolloutPercentage = @rollout, UpdatedAt = @updatedAt
            WHERE Id = @id
            """)
            .With("@id", flag.Id.ToDb());
        AddMutableValues(command, flag);

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand("DELETE FROM FeatureFlags WHERE Id = @id")
            .With("@id", id.ToDb());

        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    private static void AddMutableValues(SqliteCommand command, FeatureFlag flag) =>
        command
            .With("@name", flag.Name)
            .With("@description", flag.Description)
            .With("@isEnabled", flag.IsEnabled ? 1 : 0)
            .With("@rollout", flag.RolloutPercentage)
            .With("@updatedAt", flag.UpdatedAt.ToDb());

    private static async Task<IReadOnlyList<FeatureFlag>> ReadAllAsync(SqliteCommand command, CancellationToken cancellationToken)
    {
        var flags = new List<FeatureFlag>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            flags.Add(new FeatureFlag(
                reader.GetGuid("Id"),
                reader.GetString("Key"),
                reader.GetString("Name"),
                reader.GetNullableString("Description"),
                Enum.Parse<FlagEnvironment>(reader.GetString("Environment")),
                reader.GetBoolean("IsEnabled"),
                reader.GetInt32("RolloutPercentage"),
                reader.GetDateTimeOffset("CreatedAt"),
                reader.GetDateTimeOffset("UpdatedAt")));
        }

        return flags;
    }

    /// <summary>Makes user input match literally inside a LIKE pattern.</summary>
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
}
