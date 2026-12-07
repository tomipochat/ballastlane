#pragma warning disable CS9113 // Stub: dependencies are used once implemented.
using FeatureFlags.Application.Abstractions;
using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Users;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    TimeProvider timeProvider) : IAuthService
{
    public Task<Result<UserDto>> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<UserDto>> GetUserAsync(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
