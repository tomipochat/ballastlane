using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Users;

public interface IAuthService
{
    Task<Result<UserDto>> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken);

    Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<Result<UserDto>> GetUserAsync(Guid id, CancellationToken cancellationToken);
}
