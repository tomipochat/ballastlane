using FeatureFlags.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Controllers;

[AllowAnonymous]
[Route("api/auth")]
[ApiExplorerSettings(GroupName = ApiGroups.Identity)]
public sealed class AuthController(IAuthService auth) : ApiControllerBase
{
    private readonly IAuthService _auth = auth;

    [HttpPost("register")]
    public Task<ActionResult<UserDto>> Register(RegisterUserRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("login")]
    public Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
