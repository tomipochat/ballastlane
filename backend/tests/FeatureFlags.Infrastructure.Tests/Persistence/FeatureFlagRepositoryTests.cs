using FeatureFlags.Domain.Flags;
using Microsoft.Data.Sqlite;

namespace FeatureFlags.Infrastructure.Tests.Persistence;

public sealed class FeatureFlagRepositoryTests : IAsyncLifetime
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private SqliteTestDatabase _db = null!;

    public async ValueTask InitializeAsync() => _db = await SqliteTestDatabase.CreateAsync();

    public async ValueTask DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task AddAsync_ThenGetByIdAsync_RoundTripsEveryField()
    {
        var flag = Flag("new-checkout", FlagEnvironment.Staging, isEnabled: true, rollout: 35, description: "Redesign");

        await _db.Flags.AddAsync(flag, _ct);
        var loaded = await _db.Flags.GetByIdAsync(flag.Id, _ct);

        loaded.ShouldNotBeNull();
        loaded.ShouldSatisfyAllConditions(
            () => loaded.Id.ShouldBe(flag.Id),
            () => loaded.Key.ShouldBe("new-checkout"),
            () => loaded.Name.ShouldBe(flag.Name),
            () => loaded.Description.ShouldBe("Redesign"),
            () => loaded.Environment.ShouldBe(FlagEnvironment.Staging),
            () => loaded.IsEnabled.ShouldBeTrue(),
            () => loaded.RolloutPercentage.ShouldBe(35),
            () => loaded.CreatedAt.ShouldBe(flag.CreatedAt),
            () => loaded.UpdatedAt.ShouldBe(flag.UpdatedAt));
    }

    [Fact]
    public async Task AddAsync_WithNullDescription_RoundTripsNull()
    {
        var flag = Flag("no-description", description: null);

        await _db.Flags.AddAsync(flag, _ct);

        (await _db.Flags.GetByIdAsync(flag.Id, _ct))!.Description.ShouldBeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull() =>
        (await _db.Flags.GetByIdAsync(Guid.NewGuid(), _ct)).ShouldBeNull();

    [Fact]
    public async Task GetByKeyAsync_MatchesKeyAndEnvironment()
    {
        var staging = Flag("dark-mode", FlagEnvironment.Staging);
        var production = Flag("dark-mode", FlagEnvironment.Production);
        await _db.Flags.AddAsync(staging, _ct);
        await _db.Flags.AddAsync(production, _ct);

        (await _db.Flags.GetByKeyAsync("dark-mode", FlagEnvironment.Production, _ct))!.Id.ShouldBe(production.Id);
        (await _db.Flags.GetByKeyAsync("dark-mode", FlagEnvironment.Development, _ct)).ShouldBeNull();
    }

    [Fact]
    public async Task AddAsync_DuplicateKeyInSameEnvironment_IsRejectedByUniqueIndex()
    {
        await _db.Flags.AddAsync(Flag("dark-mode", FlagEnvironment.Staging), _ct);

        var ex = await Should.ThrowAsync<SqliteException>(() => _db.Flags.AddAsync(Flag("dark-mode", FlagEnvironment.Staging), _ct));
        ex.SqliteErrorCode.ShouldBe(19); // SQLITE_CONSTRAINT
    }

    [Fact]
    public async Task ListAsync_WithoutFilters_ReturnsAllOrderedByKeyThenEnvironment()
    {
        await _db.Flags.AddAsync(Flag("zeta", FlagEnvironment.Development), _ct);
        await _db.Flags.AddAsync(Flag("alpha", FlagEnvironment.Production), _ct);
        await _db.Flags.AddAsync(Flag("alpha", FlagEnvironment.Development), _ct);
        await _db.Flags.AddAsync(Flag("alpha", FlagEnvironment.Staging), _ct);

        var flags = await _db.Flags.ListAsync(null, null, _ct);

        flags.Select(f => (f.Key, f.Environment)).ShouldBe(
        [
            ("alpha", FlagEnvironment.Development),
            ("alpha", FlagEnvironment.Staging),
            ("alpha", FlagEnvironment.Production),
            ("zeta", FlagEnvironment.Development),
        ]);
    }

    [Fact]
    public async Task ListAsync_FiltersByEnvironment()
    {
        await _db.Flags.AddAsync(Flag("alpha", FlagEnvironment.Development), _ct);
        await _db.Flags.AddAsync(Flag("beta", FlagEnvironment.Production), _ct);

        var flags = await _db.Flags.ListAsync(FlagEnvironment.Production, null, _ct);

        flags.ShouldHaveSingleItem().Key.ShouldBe("beta");
    }

    [Fact]
    public async Task ListAsync_SearchMatchesKeyOrNameCaseInsensitively()
    {
        await _db.Flags.AddAsync(Flag("new-checkout", name: "Checkout redesign"), _ct);
        await _db.Flags.AddAsync(Flag("dark-mode", name: "Dark theme"), _ct);
        await _db.Flags.AddAsync(Flag("search-v2", name: "Faster CHECKOUT search"), _ct);

        var flags = await _db.Flags.ListAsync(null, "CheckOut", _ct);

        flags.Select(f => f.Key).ShouldBe(["new-checkout", "search-v2"], ignoreOrder: true);
    }

    [Fact]
    public async Task ListAsync_SearchTreatsWildcardsLiterally()
    {
        await _db.Flags.AddAsync(Flag("percent", name: "100% rollout"), _ct);
        await _db.Flags.AddAsync(Flag("other", name: "Something else"), _ct);

        var flags = await _db.Flags.ListAsync(null, "%", _ct);

        flags.ShouldHaveSingleItem().Key.ShouldBe("percent");
    }

    [Fact]
    public async Task UpdateAsync_PersistsMutableFields()
    {
        var flag = Flag("dark-mode", isEnabled: false, rollout: 0);
        await _db.Flags.AddAsync(flag, _ct);

        flag.Update("Dark theme", "Now with contrast", true, 75, SqliteTestDatabase.Now.AddHours(2));
        await _db.Flags.UpdateAsync(flag, _ct);

        var loaded = (await _db.Flags.GetByIdAsync(flag.Id, _ct))!;
        loaded.Name.ShouldBe("Dark theme");
        loaded.Description.ShouldBe("Now with contrast");
        loaded.IsEnabled.ShouldBeTrue();
        loaded.RolloutPercentage.ShouldBe(75);
        loaded.UpdatedAt.ShouldBe(SqliteTestDatabase.Now.AddHours(2));
        loaded.CreatedAt.ShouldBe(flag.CreatedAt);
    }

    [Fact]
    public async Task DeleteAsync_RemovesRowAndReportsWhetherItExisted()
    {
        var flag = Flag("dark-mode");
        await _db.Flags.AddAsync(flag, _ct);

        (await _db.Flags.DeleteAsync(flag.Id, _ct)).ShouldBeTrue();
        (await _db.Flags.GetByIdAsync(flag.Id, _ct)).ShouldBeNull();
        (await _db.Flags.DeleteAsync(flag.Id, _ct)).ShouldBeFalse();
    }

    private static FeatureFlag Flag(
        string key,
        FlagEnvironment environment = FlagEnvironment.Development,
        bool isEnabled = true,
        int rollout = 100,
        string name = "Some flag",
        string? description = "Description") =>
        new(Guid.CreateVersion7(), key, name, description, environment, isEnabled, rollout,
            SqliteTestDatabase.Now, SqliteTestDatabase.Now.AddMinutes(1));
}
