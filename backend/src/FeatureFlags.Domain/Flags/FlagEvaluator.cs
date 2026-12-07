namespace FeatureFlags.Domain.Flags;

/// <summary>
/// Decides whether a flag is on for a given subject (user id, session id, tenant...).
/// </summary>
public static class FlagEvaluator
{
    public static int GetBucket(string flagKey, string subjectKey) => throw new NotImplementedException();

    public static bool IsEnabledFor(FeatureFlag flag, string? subjectKey) => throw new NotImplementedException();
}
