using System.Net;
using System.Net.Http.Json;
using FeatureFlags.Application.Users;
using Microsoft.AspNetCore.Hosting;

namespace FeatureFlags.Api.Tests.Integration;

public sealed class RateLimitingTests(RateLimitingTests.StrictApiFactory factory) : IClassFixture<RateLimitingTests.StrictApiFactory>
{
    [Fact]
    public async Task AuthEndpoints_BeyondPermitLimit_Return429()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = factory.CreateClient();
        var login = new LoginRequest("demo", "WrongPassword1");

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await client.PostAsJsonAsync("/api/auth/login", login, ApiFactory.Json, ct)).StatusCode);
        }

        statuses.ShouldBe([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests]);
    }

    public sealed class StrictApiFactory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("RateLimiting:AuthPermitLimit", "2");
        }
    }
}
