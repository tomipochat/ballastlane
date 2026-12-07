using System.Text.RegularExpressions;
using FeatureFlags.Application.Common;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Flags;

/// <summary>
/// Input rules for flag requests. Returns <c>null</c> when the request is valid.
/// </summary>
public static partial class FeatureFlagValidator
{
    public const int KeyMinLength = 3;
    public const int KeyMaxLength = 64;
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public static Error? Validate(CreateFeatureFlagRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrors();
        ValidateKey(request.Key, errors);
        ValidateCommon(request.Name, request.Description, request.RolloutPercentage, errors);

        if (!Enum.IsDefined(request.Environment))
        {
            errors.Add("environment", "Environment must be Development, Staging or Production.");
        }

        return errors.HasErrors ? errors.ToError() : null;
    }

    public static Error? Validate(UpdateFeatureFlagRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrors();
        ValidateCommon(request.Name, request.Description, request.RolloutPercentage, errors);

        return errors.HasErrors ? errors.ToError() : null;
    }

    private static void ValidateKey(string? key, ValidationErrors errors)
    {
        if (string.IsNullOrEmpty(key) || key.Length is < KeyMinLength or > KeyMaxLength)
        {
            errors.Add("key", $"Key must be between {KeyMinLength} and {KeyMaxLength} characters.");
        }
        else if (!KebabCase().IsMatch(key))
        {
            errors.Add("key", "Key must be kebab-case: lowercase letters and digits separated by single hyphens (e.g. new-checkout).");
        }
    }

    private static void ValidateCommon(string? name, string? description, int rolloutPercentage, ValidationErrors errors)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("name", "Name is required.");
        }
        else if (name.Trim().Length > NameMaxLength)
        {
            errors.Add("name", $"Name must be at most {NameMaxLength} characters.");
        }

        if (description?.Trim().Length > DescriptionMaxLength)
        {
            errors.Add("description", $"Description must be at most {DescriptionMaxLength} characters.");
        }

        if (rolloutPercentage is < FeatureFlag.MinRolloutPercentage or > FeatureFlag.MaxRolloutPercentage)
        {
            errors.Add("rolloutPercentage",
                $"Rollout must be between {FeatureFlag.MinRolloutPercentage} and {FeatureFlag.MaxRolloutPercentage}.");
        }
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex KebabCase();
}
