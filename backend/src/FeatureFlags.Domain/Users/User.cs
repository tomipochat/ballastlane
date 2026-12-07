namespace FeatureFlags.Domain.Users;

/// <summary>
/// An account that can sign in and manage flags. Only the password hash is ever stored.
/// </summary>
public sealed class User
{
    public User(Guid id, string username, string email, string passwordHash, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        Id = id;
        Username = username;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }
    public string Username { get; }
    public string Email { get; }
    public string PasswordHash { get; }
    public DateTimeOffset CreatedAt { get; }
}
