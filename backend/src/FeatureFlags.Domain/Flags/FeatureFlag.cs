namespace FeatureFlags.Domain.Flags;

/// <summary>
/// A feature toggle scoped to one environment. <see cref="Key"/> and <see cref="Environment"/>
/// identify the flag for client applications and never change after creation.
/// </summary>
/// <remarks>
/// The constructor and <see cref="Update"/> only guard invariants that must never be broken
/// (programming errors). User-facing validation with friendly messages lives in the
/// Application layer, which runs before an entity is ever built.
/// </remarks>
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
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        Id = id;
        Key = key;
        Environment = environment;
        CreatedAt = createdAt;
        Update(name, description, isEnabled, rolloutPercentage, updatedAt);
    }

    public Guid Id { get; }
    public string Key { get; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public FlagEnvironment Environment { get; }
    public bool IsEnabled { get; private set; }
    public int RolloutPercentage { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string name, string? description, bool isEnabled, int rolloutPercentage, DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(rolloutPercentage, MinRolloutPercentage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rolloutPercentage, MaxRolloutPercentage);

        Name = name;
        Description = description;
        IsEnabled = isEnabled;
        RolloutPercentage = rolloutPercentage;
        UpdatedAt = updatedAt;
    }
}
