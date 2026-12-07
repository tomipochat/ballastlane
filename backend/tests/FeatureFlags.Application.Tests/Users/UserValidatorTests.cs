using FeatureFlags.Application.Common;
using FeatureFlags.Application.Users;

namespace FeatureFlags.Application.Tests.Users;

public class UserValidatorTests
{
    [Fact]
    public void Validate_Register_WithValidRequest_ReturnsNull() =>
        UserValidator.Validate(TestData.RegisterRequest()).ShouldBeNull();

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("emoji😀")]
    [InlineData("this-username-is-way-too-long-for-us")]
    public void Validate_Register_RejectsInvalidUsername(string username) =>
        AssertFieldError(UserValidator.Validate(TestData.RegisterRequest(username: username)), "username");

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("missing@tld")]
    [InlineData("two@@example.com")]
    [InlineData("Jane <jane@example.com>")]
    public void Validate_Register_RejectsInvalidEmail(string email) =>
        AssertFieldError(UserValidator.Validate(TestData.RegisterRequest(email: email)), "email");

    [Theory]
    [InlineData("")]
    [InlineData("Sh0rt")]
    [InlineData("onlyletters")]
    [InlineData("1234567890")]
    public void Validate_Register_RejectsWeakPassword(string password) =>
        AssertFieldError(UserValidator.Validate(TestData.RegisterRequest(password: password)), "password");

    [Fact]
    public void Validate_Register_RejectsPasswordLongerThanMax() =>
        AssertFieldError(
            UserValidator.Validate(TestData.RegisterRequest(password: "a1" + new string('x', UserValidator.PasswordMaxLength))),
            "password");

    [Fact]
    public void Validate_Login_WithBothFields_ReturnsNull() =>
        UserValidator.Validate(new LoginRequest("demo", "anything")).ShouldBeNull();

    [Fact]
    public void Validate_Login_RequiresUsernameAndPassword()
    {
        var error = UserValidator.Validate(new LoginRequest(" ", ""));

        error.ShouldNotBeNull();
        error.ValidationErrors!.Keys.ShouldBe(["username", "password"], ignoreOrder: true);
    }

    private static void AssertFieldError(Error? error, string field)
    {
        error.ShouldNotBeNull();
        error.Type.ShouldBe(ErrorType.Validation);
        error.ValidationErrors.ShouldNotBeNull().ShouldContainKey(field);
    }
}
