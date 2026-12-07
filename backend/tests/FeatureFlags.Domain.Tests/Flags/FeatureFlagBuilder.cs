using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Domain.Tests.Flags;

internal static class FeatureFlagBuilder
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public static FeatureFlag Build(
        string key = "new-checkout",
        bool isEnabled = true,
        int rolloutPercentage = 100,
        FlagEnvironment environment = FlagEnvironment.Development) =>
        new(Guid.NewGuid(), key, "New checkout", "Redesigned checkout flow", environment, isEnabled, rolloutPercentage, Now, Now);
}
