using FeatureFlags.Domain.Users;
using Microsoft.Data.Sqlite;

namespace FeatureFlags.Infrastructure.Tests.Persistence;

public sealed class UserRepositoryTests : IAsyncLifetime
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private SqliteTestDatabase _db = null!;

    public async ValueTask InitializeAsync() => _db = await SqliteTestDatabase.CreateAsync();

    public async ValueTask DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task AddAsync_ThenGetByIdAsync_RoundTripsUser()
    {
        var user = NewUser("jane.doe", "jane@example.com");

        await _db.Users.AddAsync(user, _ct);
        var loaded = await _db.Users.GetByIdAsync(user.Id, _ct);

        loaded.ShouldNotBeNull();
        loaded.Username.ShouldBe("jane.doe");
        loaded.Email.ShouldBe("jane@example.com");
        loaded.PasswordHash.ShouldBe(user.PasswordHash);
        loaded.CreatedAt.ShouldBe(user.CreatedAt);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull() =>
        (await _db.Users.GetByIdAsync(Guid.NewGuid(), _ct)).ShouldBeNull();

    [Fact]
    public async Task GetByUsernameAsync_IsCaseInsensitive()
    {
        var user = NewUser("Jane.Doe", "jane@example.com");
        await _db.Users.AddAsync(user, _ct);

        (await _db.Users.GetByUsernameAsync("jane.doe", _ct))!.Id.ShouldBe(user.Id);
        (await _db.Users.GetByUsernameAsync("someone-else", _ct)).ShouldBeNull();
    }

    [Fact]
    public async Task ExistsChecks_AreCaseInsensitive()
    {
        await _db.Users.AddAsync(NewUser("jane.doe", "jane@example.com"), _ct);

        (await _db.Users.UsernameExistsAsync("JANE.DOE", _ct)).ShouldBeTrue();
        (await _db.Users.UsernameExistsAsync("john", _ct)).ShouldBeFalse();
        (await _db.Users.EmailExistsAsync("JANE@example.com", _ct)).ShouldBeTrue();
        (await _db.Users.EmailExistsAsync("john@example.com", _ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task AddAsync_DuplicateUsernameDifferingOnlyByCase_IsRejected()
    {
        await _db.Users.AddAsync(NewUser("jane.doe", "jane@example.com"), _ct);

        await Should.ThrowAsync<SqliteException>(() => _db.Users.AddAsync(NewUser("JANE.DOE", "other@example.com"), _ct));
    }

    private static User NewUser(string username, string email) =>
        new(Guid.CreateVersion7(), username, email, "PBKDF2-SHA256$1000$c2FsdA==$aGFzaA==", SqliteTestDatabase.Now);
}
