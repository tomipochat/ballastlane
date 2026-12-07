using System.Security.Claims;
using FeatureFlags.Api.Controllers;
using FeatureFlags.Application.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FeatureFlags.Api.Tests.Controllers;

public class IdentityControllersTests
{
    private static readonly UserDto Demo = new(Guid.NewGuid(), "demo", "demo@example.com", DateTimeOffset.UnixEpoch);

    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_WhenSuccessful_Returns201()
    {
        var request = new RegisterUserRequest("demo", "demo@example.com", "Demo1234!");
        _auth.RegisterAsync(request, _ct).Returns(Demo);

        var result = await new AuthController(_auth).Register(request, _ct);

        var created = result.Result.ShouldBeOfType<ObjectResult>();
        created.StatusCode.ShouldBe(StatusCodes.Status201Created);
        created.Value.ShouldBe(Demo);
    }

    [Fact]
    public async Task Register_WhenUsernameTaken_Returns409()
    {
        var request = new RegisterUserRequest("demo", "demo@example.com", "Demo1234!");
        _auth.RegisterAsync(request, _ct).Returns(UserErrors.UsernameTaken);

        var result = await new AuthController(_auth).Register(request, _ct);

        FeatureFlagsControllerTests.AssertProblem(result.Result, StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Login_WhenSuccessful_ReturnsToken()
    {
        var request = new LoginRequest("demo", "Demo1234!");
        var response = new LoginResponse("jwt", DateTimeOffset.UnixEpoch, Demo);
        _auth.LoginAsync(request, _ct).Returns(response);

        var result = await new AuthController(_auth).Login(request, _ct);

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact]
    public async Task Login_WithBadCredentials_Returns401()
    {
        var request = new LoginRequest("demo", "nope");
        _auth.LoginAsync(request, _ct).Returns(UserErrors.InvalidCredentials);

        var result = await new AuthController(_auth).Login(request, _ct);

        FeatureFlagsControllerTests.AssertProblem(result.Result, StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Me_ReturnsUserFromSubjectClaim()
    {
        _auth.GetUserAsync(Demo.Id, _ct).Returns(Demo);
        var sut = WithUser(new UsersController(_auth), new Claim(JwtRegisteredClaimNames.Sub, Demo.Id.ToString()));

        var result = await sut.Me(_ct);

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(Demo);
    }

    [Fact]
    public async Task Me_WithoutValidSubjectClaim_Returns401()
    {
        var sut = WithUser(new UsersController(_auth), new Claim(JwtRegisteredClaimNames.Sub, "not-a-guid"));

        var result = await sut.Me(_ct);

        result.Result.ShouldBeOfType<UnauthorizedResult>();
        await _auth.DidNotReceiveWithAnyArgs().GetUserAsync(default, default);
    }

    [Fact]
    public async Task Me_WhenUserNoLongerExists_Returns404()
    {
        _auth.GetUserAsync(Demo.Id, _ct).Returns(UserErrors.NotFound(Demo.Id));
        var sut = WithUser(new UsersController(_auth), new Claim(JwtRegisteredClaimNames.Sub, Demo.Id.ToString()));

        var result = await sut.Me(_ct);

        FeatureFlagsControllerTests.AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    private static T WithUser<T>(T controller, params Claim[] claims) where T : ControllerBase
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) },
        };
        return controller;
    }
}
