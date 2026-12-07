using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Users;

/// <summary>
/// Input rules for registration and login. Returns <c>null</c> when the request is valid.
/// </summary>
public static class UserValidator
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 254;

    public static Error? Validate(RegisterUserRequest request) => throw new NotImplementedException();

    public static Error? Validate(LoginRequest request) => throw new NotImplementedException();
}
