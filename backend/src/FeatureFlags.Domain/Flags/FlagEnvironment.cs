namespace FeatureFlags.Domain.Flags;

/// <summary>
/// Deployment stage a flag applies to. Flags are promoted Development → Staging → Production.
/// </summary>
public enum FlagEnvironment
{
    Development = 0,
    Staging = 1,
    Production = 2,
}
