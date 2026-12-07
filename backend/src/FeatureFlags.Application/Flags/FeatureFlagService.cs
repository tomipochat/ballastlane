#pragma warning disable CS9113 // Stub: dependencies are used once implemented.
using FeatureFlags.Application.Abstractions;
using FeatureFlags.Application.Common;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Flags;

public sealed class FeatureFlagService(IFeatureFlagRepository repository, TimeProvider timeProvider) : IFeatureFlagService
{
    public Task<IReadOnlyList<FeatureFlagDto>> ListAsync(FlagEnvironment? environment, string? search, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<FeatureFlagDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<FeatureFlagDto>> CreateAsync(CreateFeatureFlagRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<FeatureFlagDto>> UpdateAsync(Guid id, UpdateFeatureFlagRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<Success>> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<FlagEvaluationDto>> EvaluateAsync(string key, FlagEnvironment environment, string? subjectKey, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
