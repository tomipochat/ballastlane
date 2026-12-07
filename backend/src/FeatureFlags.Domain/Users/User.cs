namespace FeatureFlags.Domain.Users;

/// <summary>
/// An account that can sign in and manage flags. Only the password hash is ever stored.
/// </summary>
public sealed class User
{
    public User(Guid id, string username, string email, string passwordHash, DateTimeOffset createdAt)
    {
        throw new NotImplementedException();
    }

    public Guid Id { get; }
    public string Username { get; } = string.Empty;
    public string Email { get; } = string.Empty;
    public string PasswordHash { get; } = string.Empty;
    public DateTimeOffset CreatedAt { get; }
}
