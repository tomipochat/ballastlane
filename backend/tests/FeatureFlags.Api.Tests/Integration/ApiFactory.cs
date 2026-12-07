using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FeatureFlags.Application.Users;
using FeatureFlags.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace FeatureFlags.Api.Tests.Integration;

/// <summary>
/// Boots the real API (middleware, auth, controllers, SQLite) in memory.
/// Each factory gets its own private in-memory database, seeded with demo data.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _connectionString = $"Data Source=api-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _anchor;

    public ApiFactory()
    {
        // Keeps the shared in-memory database alive for the factory's lifetime.
        _anchor = new SqliteConnection(_connectionString);
        _anchor.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:ConnectionString", _connectionString);
        builder.UseSetting("Database:SeedDemoData", "true");
        builder.UseSetting("Jwt:Issuer", "feature-flags-tests");
        builder.UseSetting("Jwt:Audience", "feature-flags-tests");
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-at-least-32-bytes");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "1000");
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string username = DatabaseInitializer.DemoUsername,
        string password = DatabaseInitializer.DemoPassword)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password), Json);
        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _anchor.Dispose();
        }
    }
}
