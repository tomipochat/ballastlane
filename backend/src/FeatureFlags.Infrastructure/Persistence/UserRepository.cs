using FeatureFlags.Application.Abstractions;
using FeatureFlags.Domain.Users;
using Microsoft.Data.Sqlite;

namespace FeatureFlags.Infrastructure.Persistence;

/// <summary>
/// Username and Email columns are declared COLLATE NOCASE, so equality and the unique
/// indexes are case-insensitive without any LOWER() calls here.
/// </summary>
public sealed class UserRepository(ISqliteConnectionFactory connectionFactory) : IUserRepository
{
    private const string SelectColumns = "SELECT Id, Username, Email, PasswordHash, CreatedAt FROM Users";

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        QuerySingleAsync(SelectColumns + " WHERE Id = @value", id.ToDb(), cancellationToken);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken) =>
        QuerySingleAsync(SelectColumns + " WHERE Username = @value", username, cancellationToken);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken) =>
        ExistsAsync("SELECT EXISTS (SELECT 1 FROM Users WHERE Username = @value)", username, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        ExistsAsync("SELECT EXISTS (SELECT 1 FROM Users WHERE Email = @value)", email, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(
            "INSERT INTO Users (Id, Username, Email, PasswordHash, CreatedAt) VALUES (@id, @username, @email, @hash, @createdAt)")
            .With("@id", user.Id.ToDb())
            .With("@username", user.Username)
            .With("@email", user.Email)
            .With("@hash", user.PasswordHash)
            .With("@createdAt", user.CreatedAt.ToDb());

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<User?> QuerySingleAsync(string sql, string value, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(sql).With("@value", value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? Map(reader) : null;
    }

    private async Task<bool> ExistsAsync(string sql, string value, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand(sql).With("@value", value);

        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture) == 1;
    }

    private static User Map(SqliteDataReader reader) =>
        new(
            reader.GetGuid("Id"),
            reader.GetString("Username"),
            reader.GetString("Email"),
            reader.GetString("PasswordHash"),
            reader.GetDateTimeOffset("CreatedAt"));
}
