using FeatureFlags.Application.Flags;
using FeatureFlags.Application.Users;
using FeatureFlags.Domain.Flags;
using FeatureFlags.Domain.Users;

namespace FeatureFlags.Application.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public static FeatureFlag Flag(
        string key = "new-checkout",
        FlagEnvironment environment = FlagEnvironment.Development,
        bool isEnabled = true,
        int rolloutPercentage = 100,
        Guid? id = null) =>
        new(id ?? Guid.NewGuid(), key, "New checkout", "Redesigned checkout flow", environment, isEnabled,
            rolloutPercentage, Now.AddDays(-1), Now.AddDays(-1));

    public static CreateFeatureFlagRequest CreateRequest(
        string key = "new-checkout",
        string name = "New checkout",
        string? description = "Redesigned checkout flow",
        FlagEnvironment environment = FlagEnvironment.Development,
        bool isEnabled = true,
        int rolloutPercentage = 100) =>
        new(key, name, description, environment, isEnabled, rolloutPercentage);

    public static UpdateFeatureFlagRequest UpdateRequest(
        string name = "New checkout v2",
        string? description = "Updated",
        bool isEnabled = true,
        int rolloutPercentage = 50) =>
        new(name, description, isEnabled, rolloutPercentage);

    public static User User(string username = "demo", string passwordHash = "hashed") =>
        new(Guid.NewGuid(), username, $"{username}@example.com", passwordHash, Now.AddDays(-7));

    public static RegisterUserRequest RegisterRequest(
        string username = "jane.doe",
        string email = "jane@example.com",
        string password = "Sup3rSecret") =>
        new(username, email, password);
}
