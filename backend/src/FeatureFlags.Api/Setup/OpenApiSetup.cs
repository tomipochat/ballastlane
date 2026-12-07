using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace FeatureFlags.Api;

/// <summary>
/// One OpenAPI document per API (see <see cref="ApiGroups"/>), browsable with Scalar at /scalar.
/// </summary>
public static class OpenApiSetup
{
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(ApiGroups.Flags, options => Configure(options, "Feature Flags API",
            "Create, read, update and delete feature flags, and evaluate them for a subject."));
        services.AddOpenApi(ApiGroups.Identity, options => Configure(options, "Identity API",
            "Register, log in (JWT) and read the current user."));
        return services;
    }

    public static WebApplication MapApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options => options
            .WithTitle("Feature Flags")
            .AddDocument(ApiGroups.Flags, "Flags API")
            .AddDocument(ApiGroups.Identity, "Identity API"));
        return app;
    }

    private static void Configure(Microsoft.AspNetCore.OpenApi.OpenApiOptions options, string title, string description)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo { Title = title, Version = "v1", Description = description };
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the accessToken returned by POST /api/auth/login.",
            };
            return Task.CompletedTask;
        });

        // Mark only the endpoints that actually require a token, so the docs show the lock icon correctly.
        options.AddOperationTransformer((operation, context, _) =>
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
                });
            }

            return Task.CompletedTask;
        });
    }
}
