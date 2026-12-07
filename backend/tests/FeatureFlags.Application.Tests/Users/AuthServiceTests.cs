using FeatureFlags.Application.Abstractions;
using FeatureFlags.Application.Common;
using FeatureFlags.Application.Users;
using FeatureFlags.Domain.Users;
using Microsoft.Extensions.Time.Testing;

namespace FeatureFlags.Application.Tests.Users;

public class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly AuthService _sut;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AuthServiceTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.Arg<string>()}");
        _sut = new AuthService(_users, _hasher, _tokens, new FakeTimeProvider(TestData.Now));
    }

    // ---- Register --------------------------------------------------------------------------

    [Fact]
    public async Task RegisterAsync_WithInvalidRequest_ReturnsValidationError()
    {
        var result = await _sut.RegisterAsync(TestData.RegisterRequest(password: "weak"), _ct);

        result.Error!.Type.ShouldBe(ErrorType.Validation);
        await _users.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task RegisterAsync_WhenUsernameTaken_ReturnsConflict()
    {
        _users.UsernameExistsAsync("jane.doe", _ct).Returns(true);

        var result = await _sut.RegisterAsync(TestData.RegisterRequest(), _ct);

        result.Error.ShouldBe(UserErrors.UsernameTaken);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailTaken_ReturnsConflict()
    {
        _users.EmailExistsAsync("jane@example.com", _ct).Returns(true);

        var result = await _sut.RegisterAsync(TestData.RegisterRequest(), _ct);

        result.Error.ShouldBe(UserErrors.EmailTaken);
    }

    [Fact]
    public async Task RegisterAsync_WithValidRequest_StoresHashedPasswordAndNormalizedEmail()
    {
        var request = TestData.RegisterRequest(username: " jane.doe ", email: " Jane@Example.COM ");

        var result = await _sut.RegisterAsync(request, _ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Username.ShouldBe("jane.doe");
        result.Value.Email.ShouldBe("jane@example.com");
        result.Value.CreatedAt.ShouldBe(TestData.Now);
        await _users.Received(1).AddAsync(
            Arg.Is<User>(u => u.Username == "jane.doe"
                && u.Email == "jane@example.com"
                && u.PasswordHash == "hashed:Sup3rSecret"),
            _ct);
    }

    // ---- Login -----------------------------------------------------------------------------

    [Fact]
    public async Task LoginAsync_WithMissingFields_ReturnsValidationError()
    {
        var result = await _sut.LoginAsync(new LoginRequest("", ""), _ct);

        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownUser_ReturnsInvalidCredentials()
    {
        var result = await _sut.LoginAsync(new LoginRequest("ghost", "Whatever1"), _ct);

        result.Error.ShouldBe(UserErrors.InvalidCredentials);
        _tokens.DidNotReceiveWithAnyArgs().CreateToken(default!);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsSameInvalidCredentialsError()
    {
        var user = TestData.User();
        _users.GetByUsernameAsync("demo", _ct).Returns(user);
        _hasher.Verify("WrongPass1", user.PasswordHash).Returns(false);

        var result = await _sut.LoginAsync(new LoginRequest("demo", "WrongPass1"), _ct);

        result.Error.ShouldBe(UserErrors.InvalidCredentials);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenAndUser()
    {
        var user = TestData.User();
        var token = new AccessToken("jwt-token", TestData.Now.AddHours(1));
        _users.GetByUsernameAsync("demo", _ct).Returns(user);
        _hasher.Verify("Demo1234!", user.PasswordHash).Returns(true);
        _tokens.CreateToken(user).Returns(token);

        var result = await _sut.LoginAsync(new LoginRequest(" demo ", "Demo1234!"), _ct);

        result.Value.ShouldBe(new LoginResponse("jwt-token", token.ExpiresAt, UserDto.FromEntity(user)));
    }

    // ---- Current user ----------------------------------------------------------------------

    [Fact]
    public async Task GetUserAsync_WhenFound_ReturnsUser()
    {
        var user = TestData.User();
        _users.GetByIdAsync(user.Id, _ct).Returns(user);

        var result = await _sut.GetUserAsync(user.Id, _ct);

        result.Value.ShouldBe(UserDto.FromEntity(user));
    }

    [Fact]
    public async Task GetUserAsync_WhenMissing_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _sut.GetUserAsync(id, _ct);

        result.Error.ShouldBe(UserErrors.NotFound(id));
    }
}
