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
    protected ObjectResult Problem(Error error) => throw new NotImplementedException();
}
