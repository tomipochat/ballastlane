using System.Threading.RateLimiting;

namespace FeatureFlags.Api;

public static class RateLimitPolicies
{
    public const string Auth = "auth";

    private const int DefaultAuthPermitLimit = 10;

    /// <summary>
    /// Fixed window of N requests per minute per client IP on the auth endpoints.
    /// The limit is read per request so tests can raise it through configuration.
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Auth, context =>
            {
                var permitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimiting:AuthPermitLimit", DefaultAuthPermitLimit);

                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = TimeSpan.FromMinutes(1) });
            });
        });

        return services;
    }
}
