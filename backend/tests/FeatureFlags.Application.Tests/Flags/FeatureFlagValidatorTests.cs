using FeatureFlags.Application.Common;
using FeatureFlags.Application.Flags;
using FeatureFlags.Domain.Flags;

namespace FeatureFlags.Application.Tests.Flags;

public class FeatureFlagValidatorTests
{
    [Fact]
    public void Validate_Create_WithValidRequest_ReturnsNull() =>
        FeatureFlagValidator.Validate(TestData.CreateRequest()).ShouldBeNull();

    [Theory]
    [InlineData("checkout")]
    [InlineData("new-checkout-v2")]
    [InlineData("a1b")]
    public void Validate_Create_AcceptsKebabCaseKeys(string key) =>
        FeatureFlagValidator.Validate(TestData.CreateRequest(key: key)).ShouldBeNull();

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("New-Checkout")]
    [InlineData("new_checkout")]
    [InlineData("new checkout")]
    [InlineData("-checkout")]
    [InlineData("checkout-")]
    [InlineData("new--checkout")]
    public void Validate_Create_RejectsInvalidKeys(string key) =>
        AssertFieldError(FeatureFlagValidator.Validate(TestData.CreateRequest(key: key)), "key");

    [Fact]
    public void Validate_Create_RejectsKeyLongerThanMax() =>
        AssertFieldError(
            FeatureFlagValidator.Validate(TestData.CreateRequest(key: new string('a', FeatureFlagValidator.KeyMaxLength + 1))),
            "key");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_Create_RejectsBlankName(string name) =>
        AssertFieldError(FeatureFlagValidator.Validate(TestData.CreateRequest(name: name)), "name");

    [Fact]
    public void Validate_Create_RejectsNameLongerThanMax() =>
        AssertFieldError(
            FeatureFlagValidator.Validate(TestData.CreateRequest(name: new string('n', FeatureFlagValidator.NameMaxLength + 1))),
            "name");

    [Fact]
    public void Validate_Create_RejectsDescriptionLongerThanMax() =>
        AssertFieldError(
            FeatureFlagValidator.Validate(TestData.CreateRequest(description: new string('d', FeatureFlagValidator.DescriptionMaxLength + 1))),
            "description");

    [Fact]
    public void Validate_Create_AllowsMissingDescription() =>
        FeatureFlagValidator.Validate(TestData.CreateRequest(description: null)).ShouldBeNull();

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Validate_Create_RejectsRolloutOutOfRange(int rollout) =>
        AssertFieldError(FeatureFlagValidator.Validate(TestData.CreateRequest(rolloutPercentage: rollout)), "rolloutPercentage");

    [Fact]
    public void Validate_Create_RejectsUnknownEnvironment() =>
        AssertFieldError(FeatureFlagValidator.Validate(TestData.CreateRequest(environment: (FlagEnvironment)99)), "environment");

    [Fact]
    public void Validate_Create_ReportsEveryInvalidField()
    {
        var error = FeatureFlagValidator.Validate(TestData.CreateRequest(key: "BAD KEY", name: "", rolloutPercentage: 200));

        error.ShouldNotBeNull();
        error.ValidationErrors!.Keys.ShouldBe(["key", "name", "rolloutPercentage"], ignoreOrder: true);
    }

    [Fact]
    public void Validate_Update_WithValidRequest_ReturnsNull() =>
        FeatureFlagValidator.Validate(TestData.UpdateRequest()).ShouldBeNull();

    [Fact]
    public void Validate_Update_RejectsInvalidFields()
    {
        var error = FeatureFlagValidator.Validate(
            TestData.UpdateRequest(name: " ", description: new string('d', 501), rolloutPercentage: -5));

        error.ShouldNotBeNull();
        error.ValidationErrors!.Keys.ShouldBe(["name", "description", "rolloutPercentage"], ignoreOrder: true);
    }

    private static void AssertFieldError(Error? error, string field)
    {
        error.ShouldNotBeNull();
        error.Type.ShouldBe(ErrorType.Validation);
        error.ValidationErrors.ShouldNotBeNull().ShouldContainKey(field);
    }
}
