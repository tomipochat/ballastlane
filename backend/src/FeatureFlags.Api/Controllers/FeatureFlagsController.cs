using FeatureFlags.Application.Flags;
using FeatureFlags.Domain.Flags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FeatureFlags.Api.Controllers;

/// <summary>
/// Flags API: manage feature flags (authenticated) and evaluate them (public, for client apps).
/// </summary>
[Authorize]
[Route("api/flags")]
[ApiExplorerSettings(GroupName = ApiGroups.Flags)]
public sealed class FeatureFlagsController(IFeatureFlagService flags) : ApiControllerBase
{
    /// <summary>Lists flags, optionally filtered by environment and a search term (key or name).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FeatureFlagDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FeatureFlagDto>>> List(
        [FromQuery] FlagEnvironment? environment,
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Ok(await flags.ListAsync(environment, search, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<FeatureFlagDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeatureFlagDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await flags.GetAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    [HttpPost]
    [ProducesResponseType<FeatureFlagDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<FeatureFlagDto>> Create(CreateFeatureFlagRequest request, CancellationToken cancellationToken)
    {
        var result = await flags.CreateAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : Problem(result.Error);
    }

    /// <summary>Updates name, description, state and rollout. Key and environment are immutable.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<FeatureFlagDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<FeatureFlagDto>> Update(Guid id, UpdateFeatureFlagRequest request, CancellationToken cancellationToken)
    {
        var result = await flags.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await flags.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : Problem(result.Error);
    }

    /// <summary>
    /// Public endpoint used by client applications to ask "is this flag on for this subject?".
    /// The subject (user id, session id...) makes percentage rollouts sticky.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("evaluate/{key}")]
    [ProducesResponseType<FlagEvaluationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FlagEvaluationDto>> Evaluate(
        string key,
        [FromQuery, BindRequired] FlagEnvironment environment,
        [FromQuery] string? subject,
        CancellationToken cancellationToken)
    {
        var result = await flags.EvaluateAsync(key, environment, subject, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }
}
