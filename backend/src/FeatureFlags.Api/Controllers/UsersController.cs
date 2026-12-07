using FeatureFlags.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Controllers;

[Authorize]
[Route("api/users")]
[ApiExplorerSettings(GroupName = ApiGroups.Identity)]
public sealed class UsersController(IAuthService auth) : ApiControllerBase
{
    private readonly IAuthService _auth = auth;

    [HttpGet("me")]
    public Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
