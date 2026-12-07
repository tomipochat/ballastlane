using FeatureFlags.Application.Common;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Flags;

public static class FeatureFlagErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("flag.not_found", $"Feature flag '{id}' was not found.");

    public static Error KeyNotFound(string key, FlagEnvironment environment) =>
        Error.NotFound("flag.not_found", $"Feature flag '{key}' was not found in {environment}.");

    public static Error DuplicateKey(string key, FlagEnvironment environment) =>
        Error.Conflict("flag.duplicate_key", $"A flag with key '{key}' already exists in {environment}.");

    public static Error PromotionRequired(string key) =>
        Error.BusinessRule("flag.promotion_required",
            $"'{key}' can only be enabled in Production after it is enabled in Staging.");

    public static Error EnabledInProduction(string key) =>
        Error.BusinessRule("flag.enabled_in_production",
            $"'{key}' is enabled in Production. Disable it before deleting it.");
}
