namespace FeatureFlags.Domain.Flags;

/// <summary>
/// A feature toggle scoped to one environment. <see cref="Key"/> and <see cref="Environment"/>
/// identify the flag for client applications and never change after creation.
/// </summary>
public sealed class FeatureFlag
{
    public const int MinRolloutPercentage = 0;
    public const int MaxRolloutPercentage = 100;

    public FeatureFlag(
        Guid id,
        string key,
        string name,
        string? description,
        FlagEnvironment environment,
        bool isEnabled,
        int rolloutPercentage,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        throw new NotImplementedException();
    }

    public Guid Id { get; }
    public string Key { get; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public FlagEnvironment Environment { get; }
    public bool IsEnabled { get; private set; }
    public int RolloutPercentage { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string name, string? description, bool isEnabled, int rolloutPercentage, DateTimeOffset updatedAt) =>
        throw new NotImplementedException();
}
