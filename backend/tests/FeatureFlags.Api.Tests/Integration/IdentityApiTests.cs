using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FeatureFlags.Application.Users;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Tests.Integration;

public sealed class IdentityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_ThenLogin_ThenMe_Works()
    {
        var client = factory.CreateClient();
        var register = new RegisterUserRequest("new.user", "New.User@Example.com", "Passw0rd!");

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", register, ApiFactory.Json, _ct);
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var registered = (await registerResponse.Content.ReadFromJsonAsync<UserDto>(ApiFactory.Json, _ct))!;
        registered.Email.ShouldBe("new.user@example.com");
        (await registerResponse.Content.ReadAsStringAsync(_ct)).ShouldNotContain("password", Case.Insensitive);

        var authed = await factory.CreateAuthenticatedClientAsync("new.user", "Passw0rd!");
        var me = await authed.GetFromJsonAsync<UserDto>("/api/users/me", ApiFactory.Json, _ct);

        me.ShouldBe(registered);
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterUserRequest("weak.user", "weak@example.com", "short"), ApiFactory.Json, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ApiFactory.Json, _ct))!;
        problem.Errors.ShouldContainKey("password");
    }

    [Fact]
    public async Task Register_ExistingUsername_Returns409()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterUserRequest("DEMO", "another@example.com", "Passw0rd!"), ApiFactory.Json, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("demo", "WrongPassword1")]
    [InlineData("nobody", "Demo1234!")]
    public async Task Login_WithBadCredentials_Returns401WithGenericMessage(string username, string password)
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(username, password), ApiFactory.Json, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>(ApiFactory.Json, _ct))!;
        problem.Detail.ShouldBe(UserErrors.InvalidCredentials.Message);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/users/me", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Health_IsPublic()
    {
        var response = await factory.CreateClient().GetAsync("/health", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("flags", "/api/flags", "/api/auth/login")]
    [InlineData("identity", "/api/auth/login", "/api/flags")]
    public async Task OpenApiDocuments_AreExposedPerApi(string document, string expectedPath, string foreignPath)
    {
        var response = await factory.CreateClient().GetAsync($"/openapi/{document}.json", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(_ct));
        var paths = json.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        paths.ShouldContain(expectedPath);
        paths.ShouldNotContain(foreignPath);
    }
}
