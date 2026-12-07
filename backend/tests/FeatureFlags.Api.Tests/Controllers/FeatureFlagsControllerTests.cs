using FeatureFlags.Api.Controllers;
using FeatureFlags.Application.Common;
using FeatureFlags.Application.Flags;
using FeatureFlags.Domain.Flags;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FeatureFlags.Api.Tests.Controllers;

public class FeatureFlagsControllerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly IFeatureFlagService _service = Substitute.For<IFeatureFlagService>();
    private readonly FeatureFlagsController _sut;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public FeatureFlagsControllerTests()
    {
        _sut = new FeatureFlagsController(_service);
    }

    [Fact]
    public async Task List_ReturnsOkWithFlags()
    {
        var flags = new[] { Dto() };
        _service.ListAsync(FlagEnvironment.Staging, "check", _ct).Returns(flags);

        var result = await _sut.List(FlagEnvironment.Staging, "check", _ct);

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(flags);
    }

    [Fact]
    public async Task Get_WhenFound_ReturnsOk()
    {
        var dto = Dto();
        _service.GetAsync(dto.Id, _ct).Returns(dto);

        var result = await _sut.Get(dto.Id, _ct);

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(dto);
    }

    [Fact]
    public async Task Get_WhenMissing_Returns404Problem()
    {
        var id = Guid.NewGuid();
        _service.GetAsync(id, _ct).Returns(FeatureFlagErrors.NotFound(id));

        var result = await _sut.Get(id, _ct);

        var problem = AssertProblem(result.Result, StatusCodes.Status404NotFound);
        problem.Extensions["code"].ShouldBe("flag.not_found");
    }

    [Fact]
    public async Task Create_WhenSuccessful_Returns201WithLocation()
    {
        var request = new CreateFeatureFlagRequest("dark-mode", "Dark mode", null, FlagEnvironment.Development, true, 100);
        var dto = Dto();
        _service.CreateAsync(request, _ct).Returns(dto);

        var result = await _sut.Create(request, _ct);

        var created = result.Result.ShouldBeOfType<CreatedAtActionResult>();
        created.ActionName.ShouldBe(nameof(FeatureFlagsController.Get));
        created.RouteValues!["id"].ShouldBe(dto.Id);
        created.Value.ShouldBe(dto);
    }

    [Fact]
    public async Task Create_WithValidationError_Returns400ValidationProblem()
    {
        var request = new CreateFeatureFlagRequest("BAD", "", null, FlagEnvironment.Development, true, 100);
        _service.CreateAsync(request, _ct).Returns(Error.Validation(new Dictionary<string, string[]> { ["key"] = ["bad key"] }));

        var result = await _sut.Create(request, _ct);

        var problem = AssertProblem(result.Result, StatusCodes.Status400BadRequest).ShouldBeOfType<ValidationProblemDetails>();
        problem.Errors["key"].ShouldBe(["bad key"]);
    }

    [Fact]
    public async Task Create_WithDuplicateKey_Returns409()
    {
        var request = new CreateFeatureFlagRequest("dark-mode", "Dark mode", null, FlagEnvironment.Development, true, 100);
        _service.CreateAsync(request, _ct).Returns(FeatureFlagErrors.DuplicateKey("dark-mode", FlagEnvironment.Development));

        var result = await _sut.Create(request, _ct);

        AssertProblem(result.Result, StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Update_WhenBusinessRuleViolated_Returns422()
    {
        var id = Guid.NewGuid();
        var request = new UpdateFeatureFlagRequest("Dark mode", null, true, 100);
        _service.UpdateAsync(id, request, _ct).Returns(FeatureFlagErrors.PromotionRequired("dark-mode"));

        var result = await _sut.Update(id, request, _ct);

        var problem = AssertProblem(result.Result, StatusCodes.Status422UnprocessableEntity);
        problem.Detail.ShouldNotBeNull().ShouldContain("Staging");
    }

    [Fact]
    public async Task Update_WhenSuccessful_ReturnsOk()
    {
        var dto = Dto();
        var request = new UpdateFeatureFlagRequest("Dark mode", null, true, 100);
        _service.UpdateAsync(dto.Id, request, _ct).Returns(dto);

        var result = await _sut.Update(dto.Id, request, _ct);

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(dto);
    }

    [Fact]
    public async Task Delete_WhenSuccessful_Returns204()
    {
        var id = Guid.NewGuid();
        _service.DeleteAsync(id, _ct).Returns(new Success());

        var result = await _sut.Delete(id, _ct);

        result.ShouldBeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_WhenMissing_Returns404()
    {
        var id = Guid.NewGuid();
        _service.DeleteAsync(id, _ct).Returns(FeatureFlagErrors.NotFound(id));

        var result = await _sut.Delete(id, _ct);

        AssertProblem(result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Evaluate_ReturnsOkWithDecision()
    {
        var evaluation = new FlagEvaluationDto("dark-mode", FlagEnvironment.Production, "user-1", true);
        _service.EvaluateAsync("dark-mode", FlagEnvironment.Production, "user-1", _ct).Returns(evaluation);

        var result = await _sut.Evaluate("dark-mode", FlagEnvironment.Production, "user-1", _ct);

        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(evaluation);
    }

    internal static ProblemDetails AssertProblem(IActionResult? result, int status)
    {
        var objectResult = result.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe(status);
        var problem = objectResult.Value.ShouldBeAssignableTo<ProblemDetails>()!;
        problem.Status.ShouldBe(status);
        return problem;
    }

    private static FeatureFlagDto Dto() =>
        new(Guid.NewGuid(), "dark-mode", "Dark mode", null, FlagEnvironment.Development, true, 100, Now, Now);
}
