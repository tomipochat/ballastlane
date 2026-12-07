using FeatureFlags.Application.Abstractions;
using FeatureFlags.Application.Common;
using FeatureFlags.Domain.Users;

namespace FeatureFlags.Application.Users;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    TimeProvider timeProvider) : IAuthService
{
    public async Task<Result<UserDto>> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        if (UserValidator.Validate(request) is { } validationError)
        {
            return validationError;
        }

        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await users.UsernameExistsAsync(username, cancellationToken).ConfigureAwait(false))
        {
            return UserErrors.UsernameTaken;
        }

        if (await users.EmailExistsAsync(email, cancellationToken).ConfigureAwait(false))
        {
            return UserErrors.EmailTaken;
        }

        var now = timeProvider.GetUtcNow();
        var user = new User(Guid.CreateVersion7(now), username, email, passwordHasher.Hash(request.Password), now);

        await users.AddAsync(user, cancellationToken).ConfigureAwait(false);
        return UserDto.FromEntity(user);
    }

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (UserValidator.Validate(request) is { } validationError)
        {
            return validationError;
        }

        var user = await users.GetByUsernameAsync(request.Username.Trim(), cancellationToken).ConfigureAwait(false);

        // Unknown user and wrong password return the same error so the API can't be used to probe usernames.
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return UserErrors.InvalidCredentials;
        }

        var token = tokenService.CreateToken(user);
        return new LoginResponse(token.Token, token.ExpiresAt, UserDto.FromEntity(user));
    }

    public async Task<Result<UserDto>> GetUserAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return user is null ? UserErrors.NotFound(id) : UserDto.FromEntity(user);
    }
}
