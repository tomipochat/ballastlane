using FeatureFlags.Domain.Users;

namespace FeatureFlags.Application.Users;

public sealed record UserDto(Guid Id, string Username, string Email, DateTimeOffset CreatedAt)
{
    public static UserDto FromEntity(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new(user.Id, user.Username, user.Email, user.CreatedAt);
    }
}

public sealed record RegisterUserRequest(string Username, string Email, string Password);

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);
