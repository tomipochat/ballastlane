using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Abstractions;

/// <summary>
/// Persistence port for flags. Implemented in Infrastructure; the Application layer
/// never knows which database (or SQL) is behind it.
/// </summary>
public interface IFeatureFlagRepository
{
    Task<IReadOnlyList<FeatureFlag>> ListAsync(FlagEnvironment? environment, string? search, CancellationToken cancellationToken);

    Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<FeatureFlag?> GetByKeyAsync(string key, FlagEnvironment environment, CancellationToken cancellationToken);

    Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken);

    Task UpdateAsync(FeatureFlag flag, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
