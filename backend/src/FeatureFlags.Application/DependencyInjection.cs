using FeatureFlags.Application.Flags;
using FeatureFlags.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace FeatureFlags.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IFeatureFlagService, FeatureFlagService>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
