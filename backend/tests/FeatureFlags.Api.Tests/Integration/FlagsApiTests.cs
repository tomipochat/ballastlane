using System.Net;
using System.Net.Http.Json;
using FeatureFlags.Application.Flags;
using FeatureFlags.Domain.Flags;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Tests.Integration;

public sealed class FlagsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/flags")]
    [InlineData("POST", "/api/flags")]
    [InlineData("GET", "/api/flags/0196f4a8-0000-7000-8000-000000000000")]
    [InlineData("PUT", "/api/flags/0196f4a8-0000-7000-8000-000000000000")]
    [InlineData("DELETE", "/api/flags/0196f4a8-0000-7000-8000-000000000000")]
    public async Task CrudEndpoints_WithoutToken_Return401(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await factory.CreateClient().SendAsync(request, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CrudEndpoints_WithTamperedToken_Return401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ4In0.invalid");

        var response = await client.GetAsync("/api/flags", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_ReturnsSeededFlags_WithEnumsAsStrings()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/flags?environment=Production", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(_ct)).ShouldContain("\"environment\":\"Production\"");
        var flags = await response.Content.ReadFromJsonAsync<FeatureFlagDto[]>(ApiFactory.Json, _ct);
        flags.ShouldNotBeEmpty();
        flags!.ShouldAllBe(f => f.Environment == FlagEnvironment.Production);
    }

    [Fact]
    public async Task FullCrudLifecycle_Works()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var create = new CreateFeatureFlagRequest("lifecycle-flag", "Lifecycle", "Created by test", FlagEnvironment.Development, false, 0);

        // Create
        var createResponse = await client.PostAsJsonAsync("/api/flags", create, ApiFactory.Json, _ct);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = (await createResponse.Content.ReadFromJsonAsync<FeatureFlagDto>(ApiFactory.Json, _ct))!;
        createResponse.Headers.Location!.AbsolutePath.ShouldBe($"/api/flags/{created.Id}");

        // Read
        var fetched = await client.GetFromJsonAsync<FeatureFlagDto>($"/api/flags/{created.Id}", ApiFactory.Json, _ct);
        fetched.ShouldBe(created);

        // Update
        var update = new UpdateFeatureFlagRequest("Lifecycle v2", null, true, 40);
        var updateResponse = await client.PutAsJsonAsync($"/api/flags/{created.Id}", update, ApiFactory.Json, _ct);
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = (await updateResponse.Content.ReadFromJsonAsync<FeatureFlagDto>(ApiFactory.Json, _ct))!;
        updated.Name.ShouldBe("Lifecycle v2");
        updated.IsEnabled.ShouldBeTrue();
        updated.RolloutPercentage.ShouldBe(40);

        // Delete
        (await client.DeleteAsync($"/api/flags/{created.Id}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/flags/{created.Id}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_WithInvalidBody_Returns400WithFieldErrors()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var create = new CreateFeatureFlagRequest("Bad Key", "", null, FlagEnvironment.Development, true, 150);

        var response = await client.PostAsJsonAsync("/api/flags", create, ApiFactory.Json, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ApiFactory.Json, _ct))!;
        problem.Errors.Keys.ShouldBe(["key", "name", "rolloutPercentage"], ignoreOrder: true);
    }

    [Fact]
    public async Task Create_WithUnknownEnvironmentString_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        using var body = new StringContent(
            """{"key":"x-flag","name":"X","environment":"Moon","isEnabled":false,"rolloutPercentage":0}""",
            System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/flags", body, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_DuplicateKeyInEnvironment_Returns409()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var create = new CreateFeatureFlagRequest("dark-mode", "Dark mode", null, FlagEnvironment.Development, true, 100);

        var response = await client.PostAsJsonAsync("/api/flags", create, ApiFactory.Json, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_EnabledInProductionWithoutStaging_Returns422()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var create = new CreateFeatureFlagRequest("straight-to-prod", "YOLO", null, FlagEnvironment.Production, true, 100);

        var response = await client.PostAsJsonAsync("/api/flags", create, ApiFactory.Json, _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>(ApiFactory.Json, _ct))!;
        problem.Extensions["code"]!.ToString().ShouldBe("flag.promotion_required");
    }

    [Fact]
    public async Task Evaluate_IsPublicAndReturnsDecision()
    {
        var response = await factory.CreateClient()
            .GetAsync("/api/flags/evaluate/dark-mode?environment=Production&subject=user-42", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var evaluation = (await response.Content.ReadFromJsonAsync<FlagEvaluationDto>(ApiFactory.Json, _ct))!;
        evaluation.ShouldBe(new FlagEvaluationDto("dark-mode", FlagEnvironment.Production, "user-42", true));
    }

    [Fact]
    public async Task Evaluate_UnknownFlag_Returns404()
    {
        var response = await factory.CreateClient().GetAsync("/api/flags/evaluate/nope?environment=Production", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Evaluate_WithoutEnvironment_Returns400()
    {
        var response = await factory.CreateClient().GetAsync("/api/flags/evaluate/dark-mode", _ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
