using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace FeatureFlags.Domain.Flags;

/// <summary>
/// Decides whether a flag is on for a given subject (user id, session id, tenant...).
/// </summary>
/// <remarks>
/// Percentage rollouts must be sticky: the same subject has to get the same answer on every
/// request and on every server. <see cref="string.GetHashCode()"/> is randomized per process,
/// so the bucket is derived from a SHA-256 of "flagKey:subjectKey" instead. Including the flag
/// key means a subject in the first 10% of one flag is not automatically in the first 10% of all.
/// </remarks>
public static class FlagEvaluator
{
    private const int BucketCount = 100;

    public static int GetBucket(string flagKey, string subjectKey)
    {
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(Encoding.UTF8.GetBytes($"{flagKey}:{subjectKey}"), hash);
        return (int)(BinaryPrimitives.ReadUInt32BigEndian(hash) % BucketCount);
    }

    public static bool IsEnabledFor(FeatureFlag flag, string? subjectKey)
    {
        ArgumentNullException.ThrowIfNull(flag);

        if (!flag.IsEnabled || flag.RolloutPercentage == FeatureFlag.MinRolloutPercentage)
        {
            return false;
        }

        if (flag.RolloutPercentage == FeatureFlag.MaxRolloutPercentage)
        {
            return true;
        }

        // A partial rollout needs a stable subject to bucket; without one we fail closed.
        return !string.IsNullOrEmpty(subjectKey) && GetBucket(flag.Key, subjectKey) < flag.RolloutPercentage;
    }
}
