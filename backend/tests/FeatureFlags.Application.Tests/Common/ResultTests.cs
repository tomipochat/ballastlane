using FeatureFlags.Application.Common;

namespace FeatureFlags.Application.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Success_ExposesValue()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Failure_ExposesErrorAndGuardsValue()
    {
        var error = Error.NotFound("thing.not_found", "Missing");
        Result<int> result = error;

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldBe(error);
        Should.Throw<InvalidOperationException>(() => result.Value);
    }
}
