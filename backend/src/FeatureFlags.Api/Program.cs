using System.Text.Json.Serialization;
using FeatureFlags.Api;
using FeatureFlags.Application;
using FeatureFlags.Infrastructure;
using FeatureFlags.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddJwtAuthentication()
    .AddApiRateLimiting()
    .AddApiDocumentation()
    .AddProblemDetails()
    .AddHealthChecks();

builder.Services
    .AddControllers(options =>
    {
        // All input validation lives in the Application layer; don't let MVC invent [Required]
        // rules from nullable annotations and produce a second, differently shaped 400.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (!app.Environment.IsProduction())
{
    app.MapApiDocumentation();
}

app.MapControllers();
app.MapHealthChecks("/health").ExcludeFromDescription();

await InitializeDatabaseAsync(app);
await app.RunAsync();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    var initializer = app.Services.GetRequiredService<DatabaseInitializer>();
    await initializer.EnsureSchemaAsync(CancellationToken.None);

    if (app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value.SeedDemoData)
    {
        await initializer.SeedAsync(CancellationToken.None);
    }
}

/// <summary>Entry point; partial so integration tests can reference it from WebApplicationFactory.</summary>
public partial class Program;
