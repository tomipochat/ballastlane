using FeatureFlags.Application.Abstractions;
using FeatureFlags.Application.Common;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Flags;

/// <summary>
/// Flag use cases. Validation runs first, then the business rules that need the data store,
/// and only then is anything persisted.
/// </summary>
public sealed class FeatureFlagService(IFeatureFlagRepository repository, TimeProvider timeProvider) : IFeatureFlagService
{
    public async Task<IReadOnlyList<FeatureFlagDto>> ListAsync(FlagEnvironment? environment, string? search, CancellationToken cancellationToken)
    {
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var flags = await repository.ListAsync(environment, term, cancellationToken).ConfigureAwait(false);
        return [.. flags.Select(FeatureFlagDto.FromEntity)];
    }

    public async Task<Result<FeatureFlagDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var flag = await repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return flag is null ? FeatureFlagErrors.NotFound(id) : FeatureFlagDto.FromEntity(flag);
    }

    public async Task<Result<FeatureFlagDto>> CreateAsync(CreateFeatureFlagRequest request, CancellationToken cancellationToken)
    {
        if (FeatureFlagValidator.Validate(request) is { } validationError)
        {
            return validationError;
        }

        var existing = await repository.GetByKeyAsync(request.Key, request.Environment, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            return FeatureFlagErrors.DuplicateKey(request.Key, request.Environment);
        }

        if (request.IsEnabled && !await CanBeEnabledAsync(request.Key, request.Environment, cancellationToken).ConfigureAwait(false))
        {
            return FeatureFlagErrors.PromotionRequired(request.Key);
        }

        var now = timeProvider.GetUtcNow();
        var flag = new FeatureFlag(
            Guid.CreateVersion7(now),
            request.Key,
            request.Name.Trim(),
            NormalizeDescription(request.Description),
            request.Environment,
            request.IsEnabled,
            request.RolloutPercentage,
            now,
            now);

        await repository.AddAsync(flag, cancellationToken).ConfigureAwait(false);
        return FeatureFlagDto.FromEntity(flag);
    }

    public async Task<Result<FeatureFlagDto>> UpdateAsync(Guid id, UpdateFeatureFlagRequest request, CancellationToken cancellationToken)
    {
        if (FeatureFlagValidator.Validate(request) is { } validationError)
        {
            return validationError;
        }

        var flag = await repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (flag is null)
        {
            return FeatureFlagErrors.NotFound(id);
        }

        // The promotion rule guards the transition to "on"; editing an already-live flag is allowed.
        var isBeingEnabled = request.IsEnabled && !flag.IsEnabled;
        if (isBeingEnabled && !await CanBeEnabledAsync(flag.Key, flag.Environment, cancellationToken).ConfigureAwait(false))
        {
            return FeatureFlagErrors.PromotionRequired(flag.Key);
        }

        flag.Update(
            request.Name.Trim(),
            NormalizeDescription(request.Description),
            request.IsEnabled,
            request.RolloutPercentage,
            timeProvider.GetUtcNow());

        await repository.UpdateAsync(flag, cancellationToken).ConfigureAwait(false);
        return FeatureFlagDto.FromEntity(flag);
    }

    public async Task<Result<Success>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var flag = await repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (flag is null)
        {
            return FeatureFlagErrors.NotFound(id);
        }

        if (flag is { Environment: FlagEnvironment.Production, IsEnabled: true })
        {
            return FeatureFlagErrors.EnabledInProduction(flag.Key);
        }

        var deleted = await repository.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        return deleted ? new Success() : FeatureFlagErrors.NotFound(id);
    }

    public async Task<Result<FlagEvaluationDto>> EvaluateAsync(string key, FlagEnvironment environment, string? subjectKey, CancellationToken cancellationToken)
    {
        var flag = await repository.GetByKeyAsync(key, environment, cancellationToken).ConfigureAwait(false);
        if (flag is null)
        {
            return FeatureFlagErrors.KeyNotFound(key, environment);
        }

        return new FlagEvaluationDto(flag.Key, flag.Environment, subjectKey, FlagEvaluator.IsEnabledFor(flag, subjectKey));
    }

    /// <summary>
    /// Promotion rule: a flag may only be switched on in Production once the same key is on in Staging.
    /// </summary>
    private async Task<bool> CanBeEnabledAsync(string key, FlagEnvironment environment, CancellationToken cancellationToken)
    {
        if (environment != FlagEnvironment.Production)
        {
            return true;
        }

        var staging = await repository.GetByKeyAsync(key, FlagEnvironment.Staging, cancellationToken).ConfigureAwait(false);
        return staging is { IsEnabled: true };
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
