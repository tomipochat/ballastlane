using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Flags;

public sealed record FeatureFlagDto(
    Guid Id,
    string Key,
    string Name,
    string? Description,
    FlagEnvironment Environment,
    bool IsEnabled,
    int RolloutPercentage,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static FeatureFlagDto FromEntity(FeatureFlag flag)
    {
        ArgumentNullException.ThrowIfNull(flag);
        return new(flag.Id, flag.Key, flag.Name, flag.Description, flag.Environment, flag.IsEnabled,
            flag.RolloutPercentage, flag.CreatedAt, flag.UpdatedAt);
    }
}

public sealed record CreateFeatureFlagRequest(
    string Key,
    string Name,
    string? Description,
    FlagEnvironment Environment,
    bool IsEnabled,
    int RolloutPercentage);

/// <summary>
/// Key and environment are deliberately absent: they identify the flag for client apps and are immutable.
/// </summary>
public sealed record UpdateFeatureFlagRequest(
    string Name,
    string? Description,
    bool IsEnabled,
    int RolloutPercentage);

public sealed record FlagEvaluationDto(string Key, FlagEnvironment Environment, string? SubjectKey, bool Enabled);
