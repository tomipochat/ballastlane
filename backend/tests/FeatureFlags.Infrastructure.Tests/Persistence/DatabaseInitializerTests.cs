using FeatureFlags.Domain.Flags;
using FeatureFlags.Infrastructure.Persistence;
using FeatureFlags.Infrastructure.Security;

namespace FeatureFlags.Infrastructure.Tests.Persistence;

public sealed class DatabaseInitializerTests : IAsyncLifetime
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private SqliteTestDatabase _db = null!;

    public async ValueTask InitializeAsync() => _db = await SqliteTestDatabase.CreateAsync(withSchema: false);

    public async ValueTask DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task EnsureSchemaAsync_CreatesTables_AndIsIdempotent()
    {
        await _db.Initializer.EnsureSchemaAsync(_ct);
        await _db.Initializer.EnsureSchemaAsync(_ct);

        (await _db.CountAsync("FeatureFlags")).ShouldBe(0);
        (await _db.CountAsync("Users")).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_CreatesDemoUserWithWorkingPassword()
    {
        await _db.Initializer.EnsureSchemaAsync(_ct);
        await _db.Initializer.SeedAsync(_ct);

        var demo = await _db.Users.GetByUsernameAsync(DatabaseInitializer.DemoUsername, _ct);
        demo.ShouldNotBeNull();
        new Pbkdf2PasswordHasher().Verify(DatabaseInitializer.DemoPassword, demo.PasswordHash).ShouldBeTrue();
    }

    [Fact]
    public async Task SeedAsync_CreatesSampleFlagsAcrossEnvironments()
    {
        await _db.Initializer.EnsureSchemaAsync(_ct);
        await _db.Initializer.SeedAsync(_ct);

        var flags = await _db.Flags.ListAsync(null, null, _ct);

        flags.Count.ShouldBeGreaterThanOrEqualTo(5);
        flags.Select(f => f.Environment).Distinct().Count().ShouldBe(3);
    }

    [Fact]
    public async Task SeedAsync_RespectsThePromotionRule()
    {
        await _db.Initializer.EnsureSchemaAsync(_ct);
        await _db.Initializer.SeedAsync(_ct);

        var flags = await _db.Flags.ListAsync(null, null, _ct);

        foreach (var production in flags.Where(f => f is { Environment: FlagEnvironment.Production, IsEnabled: true }))
        {
            flags.ShouldContain(f => f.Key == production.Key && f.Environment == FlagEnvironment.Staging && f.IsEnabled,
                $"'{production.Key}' is on in Production but not in Staging");
        }
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicateData()
    {
        await _db.Initializer.EnsureSchemaAsync(_ct);
        await _db.Initializer.SeedAsync(_ct);
        var flagCount = await _db.CountAsync("FeatureFlags");

        await _db.Initializer.SeedAsync(_ct);

        (await _db.CountAsync("FeatureFlags")).ShouldBe(flagCount);
        (await _db.CountAsync("Users")).ShouldBe(1);
    }
}
