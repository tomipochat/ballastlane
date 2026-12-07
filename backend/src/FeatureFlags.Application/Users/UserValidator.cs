using System.Net.Mail;
using System.Text.RegularExpressions;
using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Users;

/// <summary>
/// Input rules for registration and login. Returns <c>null</c> when the request is valid.
/// </summary>
public static partial class UserValidator
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 254;

    public static Error? Validate(RegisterUserRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrors();

        if (!UsernamePattern().IsMatch(request.Username?.Trim() ?? string.Empty))
        {
            errors.Add("username", "Username must be 3-32 characters: letters, digits, '.', '_' or '-'.");
        }

        if (!IsValidEmail(request.Email?.Trim()))
        {
            errors.Add("email", "A valid email address is required.");
        }

        var password = request.Password ?? string.Empty;
        if (password.Length is < PasswordMinLength or > PasswordMaxLength)
        {
            errors.Add("password", $"Password must be between {PasswordMinLength} and {PasswordMaxLength} characters.");
        }
        else if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            errors.Add("password", "Password must contain at least one letter and one digit.");
        }

        return errors.HasErrors ? errors.ToError() : null;
    }

    public static Error? Validate(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrors();

        if (string.IsNullOrWhiteSpace(request.Username))
        {
            errors.Add("username", "Username is required.");
        }

        if (string.IsNullOrEmpty(request.Password))
        {
            errors.Add("password", "Password is required.");
        }

        return errors.HasErrors ? errors.ToError() : null;
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > EmailMaxLength)
        {
            return false;
        }

        // MailAddress accepts display names ("Jane <jane@x.com>") and dot-less domains,
        // so also require the parsed address to be the whole input and the domain to have a TLD.
        return MailAddress.TryCreate(email, out var address)
            && address.Address == email
            && address.Host.Contains('.', StringComparison.Ordinal);
    }

    [GeneratedRegex("^[A-Za-z0-9._-]{3,32}$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernamePattern();
}
