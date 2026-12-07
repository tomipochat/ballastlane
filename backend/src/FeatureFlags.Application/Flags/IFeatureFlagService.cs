using FeatureFlags.Application.Common;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Flags;

public interface IFeatureFlagService
{
    Task<IReadOnlyList<FeatureFlagDto>> ListAsync(FlagEnvironment? environment, string? search, CancellationToken cancellationToken);

    Task<Result<FeatureFlagDto>> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<FeatureFlagDto>> CreateAsync(CreateFeatureFlagRequest request, CancellationToken cancellationToken);

    Task<Result<FeatureFlagDto>> UpdateAsync(Guid id, UpdateFeatureFlagRequest request, CancellationToken cancellationToken);

    Task<Result<Success>> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<FlagEvaluationDto>> EvaluateAsync(string key, FlagEnvironment environment, string? subjectKey, CancellationToken cancellationToken);
}
