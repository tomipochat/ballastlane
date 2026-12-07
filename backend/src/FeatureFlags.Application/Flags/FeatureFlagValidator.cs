using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Flags;

/// <summary>
/// Input rules for flag requests. Returns <c>null</c> when the request is valid.
/// </summary>
public static class FeatureFlagValidator
{
    public const int KeyMinLength = 3;
    public const int KeyMaxLength = 64;
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public static Error? Validate(CreateFeatureFlagRequest request) => throw new NotImplementedException();

    public static Error? Validate(UpdateFeatureFlagRequest request) => throw new NotImplementedException();
}
