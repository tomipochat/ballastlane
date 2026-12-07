using System.Security.Claims;
using FeatureFlags.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FeatureFlags.Api.Controllers;

/// <summary>
/// Identity API, authorized part: information about the signed-in user.
/// </summary>
[Authorize]
[Route("api/users")]
[ApiExplorerSettings(GroupName = ApiGroups.Identity)]
public sealed class UsersController(IAuthService auth) : ApiControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var result = await auth.GetUserAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }
}
