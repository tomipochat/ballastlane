using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Domain.Tests.Flags;

public class FlagEvaluatorTests
{
    [Fact]
    public void IsEnabledFor_DisabledFlag_IsAlwaysOff()
    {
        var flag = FeatureFlagBuilder.Build(isEnabled: false, rolloutPercentage: 100);

        FlagEvaluator.IsEnabledFor(flag, "user-1").ShouldBeFalse();
    }

    [Fact]
    public void IsEnabledFor_EnabledWithFullRollout_IsOnEvenWithoutSubject()
    {
        var flag = FeatureFlagBuilder.Build(rolloutPercentage: 100);

        FlagEvaluator.IsEnabledFor(flag, null).ShouldBeTrue();
    }

    [Fact]
    public void IsEnabledFor_EnabledWithZeroRollout_IsOff()
    {
        var flag = FeatureFlagBuilder.Build(rolloutPercentage: 0);

        FlagEvaluator.IsEnabledFor(flag, "user-1").ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IsEnabledFor_PartialRolloutWithoutSubject_IsOff(string? subject)
    {
        var flag = FeatureFlagBuilder.Build(rolloutPercentage: 99);

        FlagEvaluator.IsEnabledFor(flag, subject).ShouldBeFalse();
    }

    [Fact]
    public void GetBucket_IsDeterministicAndWithinRange()
    {
        var first = FlagEvaluator.GetBucket("new-checkout", "user-42");
        var second = FlagEvaluator.GetBucket("new-checkout", "user-42");

        first.ShouldBe(second);
        first.ShouldBeInRange(0, 99);
    }

    [Fact]
    public void IsEnabledFor_PartialRollout_MatchesSubjectBucket()
    {
        var flag = FeatureFlagBuilder.Build(rolloutPercentage: 30);

        for (var i = 0; i < 200; i++)
        {
            var subject = $"user-{i}";
            var expected = FlagEvaluator.GetBucket(flag.Key, subject) < 30;
            FlagEvaluator.IsEnabledFor(flag, subject).ShouldBe(expected);
        }
    }

    [Fact]
    public void GetBucket_DistributesSubjectsRoughlyUniformly()
    {
        const int subjects = 10_000;
        var inFirstQuarter = Enumerable.Range(0, subjects)
            .Count(i => FlagEvaluator.GetBucket("new-checkout", $"user-{i}") < 25);

        // 25% ± 2% is generous for 10k samples of a cryptographic hash.
        ((double)inFirstQuarter / subjects).ShouldBeInRange(0.23, 0.27);
    }

    [Fact]
    public void GetBucket_DependsOnFlagKey_SoRolloutsAreIndependent()
    {
        var differing = Enumerable.Range(0, 100)
            .Count(i => FlagEvaluator.GetBucket("flag-a", $"user-{i}") != FlagEvaluator.GetBucket("flag-b", $"user-{i}"));

        differing.ShouldBeGreaterThan(80);
    }
}
