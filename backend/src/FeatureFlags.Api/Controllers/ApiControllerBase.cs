using FeatureFlags.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Translates an Application <see cref="Error"/> into an RFC 9457 problem response.
    /// This is the only place that knows how business failures map to HTTP.
    /// </summary>
    protected ObjectResult Problem(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "One or more validation errors occurred."),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found."),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict."),
            ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "Business rule violated."),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized."),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error."),
        };

        var problem = error.ValidationErrors is { } fieldErrors
            ? new ValidationProblemDetails(fieldErrors.ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal))
            : new ProblemDetails();

        problem.Status = status;
        problem.Title = title;
        problem.Detail = error.Message;
        problem.Extensions["code"] = error.Code;
        if (HttpContext is not null)
        {
            problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        }

        return new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" },
        };
    }
}
