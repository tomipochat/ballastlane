using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Users;

public static class UserErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("user.not_found", $"User '{id}' was not found.");

    public static readonly Error UsernameTaken =
        Error.Conflict("user.username_taken", "That username is already taken.");

    public static readonly Error EmailTaken =
        Error.Conflict("user.email_taken", "An account with that email already exists.");

    /// <summary>
    /// Deliberately vague: it must not reveal whether the username exists.
    /// </summary>
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "Invalid username or password.");
}
