using FeatureFlags.Application.Abstractions;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Infrastructure.Persistence;

public sealed class FeatureFlagRepository(ISqliteConnectionFactory connectionFactory) : IFeatureFlagRepository
{
    private readonly ISqliteConnectionFactory _connectionFactory = connectionFactory;

    public Task<IReadOnlyList<FeatureFlag>> ListAsync(FlagEnvironment? environment, string? search, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<FeatureFlag?> GetByKeyAsync(string key, FlagEnvironment environment, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task UpdateAsync(FeatureFlag flag, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) => throw new NotImplementedException();
}
