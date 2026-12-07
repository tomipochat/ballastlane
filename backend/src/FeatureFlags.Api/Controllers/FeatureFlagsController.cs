using FeatureFlags.Application.Flags;
using FeatureFlags.Domain.Flags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Controllers;

[Authorize]
[Route("api/flags")]
[ApiExplorerSettings(GroupName = ApiGroups.Flags)]
public sealed class FeatureFlagsController(IFeatureFlagService flags) : ApiControllerBase
{
    private readonly IFeatureFlagService _flags = flags;

    [HttpGet]
    public Task<ActionResult<IReadOnlyList<FeatureFlagDto>>> List(FlagEnvironment? environment, string? search, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("{id:guid}")]
    public Task<ActionResult<FeatureFlagDto>> Get(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost]
    public Task<ActionResult<FeatureFlagDto>> Create(CreateFeatureFlagRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPut("{id:guid}")]
    public Task<ActionResult<FeatureFlagDto>> Update(Guid id, UpdateFeatureFlagRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpDelete("{id:guid}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [AllowAnonymous]
    [HttpGet("evaluate/{key}")]
    public Task<ActionResult<FlagEvaluationDto>> Evaluate(string key, FlagEnvironment environment, string? subject, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
