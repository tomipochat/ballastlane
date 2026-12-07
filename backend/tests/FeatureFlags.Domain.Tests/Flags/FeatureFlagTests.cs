using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Domain.Tests.Flags;

public class FeatureFlagTests
{
    [Fact]
    public void Constructor_WithValidArguments_SetsAllProperties()
    {
        var id = Guid.NewGuid();
        var created = FeatureFlagBuilder.Now;
        var updated = created.AddMinutes(5);

        var flag = new FeatureFlag(id, "dark-mode", "Dark mode", "Theme toggle", FlagEnvironment.Staging, true, 25, created, updated);

        flag.Id.ShouldBe(id);
        flag.Key.ShouldBe("dark-mode");
        flag.Name.ShouldBe("Dark mode");
        flag.Description.ShouldBe("Theme toggle");
        flag.Environment.ShouldBe(FlagEnvironment.Staging);
        flag.IsEnabled.ShouldBeTrue();
        flag.RolloutPercentage.ShouldBe(25);
        flag.CreatedAt.ShouldBe(created);
        flag.UpdatedAt.ShouldBe(updated);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithBlankKey_Throws(string key) =>
        Should.Throw<ArgumentException>(() => FeatureFlagBuilder.Build(key: key));

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_WithRolloutOutOfRange_Throws(int rollout) =>
        Should.Throw<ArgumentOutOfRangeException>(() => FeatureFlagBuilder.Build(rolloutPercentage: rollout));

    [Fact]
    public void Update_ChangesMutableFieldsAndTimestamp_ButKeepsIdentity()
    {
        var flag = FeatureFlagBuilder.Build(isEnabled: false, rolloutPercentage: 0);
        var later = FeatureFlagBuilder.Now.AddHours(1);

        flag.Update("Renamed", null, true, 50, later);

        flag.Name.ShouldBe("Renamed");
        flag.Description.ShouldBeNull();
        flag.IsEnabled.ShouldBeTrue();
        flag.RolloutPercentage.ShouldBe(50);
        flag.UpdatedAt.ShouldBe(later);
        flag.Key.ShouldBe("new-checkout");
        flag.CreatedAt.ShouldBe(FeatureFlagBuilder.Now);
    }

    [Fact]
    public void Update_WithRolloutOutOfRange_Throws()
    {
        var flag = FeatureFlagBuilder.Build();

        Should.Throw<ArgumentOutOfRangeException>(() => flag.Update("Name", null, true, 150, FeatureFlagBuilder.Now));
    }

    [Fact]
    public void Update_WithBlankName_Throws()
    {
        var flag = FeatureFlagBuilder.Build();

        Should.Throw<ArgumentException>(() => flag.Update(" ", null, true, 50, FeatureFlagBuilder.Now));
    }
}
