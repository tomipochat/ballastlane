using FeatureFlags.Application.Abstractions;
using FeatureFlags.Application.Common;
using FeatureFlags.Application.Flags;
using FeatureFlags.Domain.Flags;
using Microsoft.Extensions.Time.Testing;

namespace FeatureFlags.Application.Tests.Flags;

public class FeatureFlagServiceTests
{
    private readonly IFeatureFlagRepository _repository = Substitute.For<IFeatureFlagRepository>();
    private readonly FeatureFlagService _sut;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public FeatureFlagServiceTests()
    {
        _sut = new FeatureFlagService(_repository, new FakeTimeProvider(TestData.Now));
    }

    // ---- List / Get ------------------------------------------------------------------------

    [Fact]
    public async Task ListAsync_PassesFiltersAndMapsFlags()
    {
        var flag = TestData.Flag();
        _repository.ListAsync(FlagEnvironment.Staging, "check", _ct).Returns([flag]);

        var result = await _sut.ListAsync(FlagEnvironment.Staging, "check", _ct);

        result.ShouldHaveSingleItem().ShouldBe(FeatureFlagDto.FromEntity(flag));
    }

    [Fact]
    public async Task ListAsync_IgnoresBlankSearch()
    {
        _repository.ListAsync(null, null, _ct).Returns([]);

        await _sut.ListAsync(null, "   ", _ct);

        await _repository.Received(1).ListAsync(null, null, _ct);
    }

    [Fact]
    public async Task GetAsync_WhenFound_ReturnsFlag()
    {
        var flag = TestData.Flag();
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);

        var result = await _sut.GetAsync(flag.Id, _ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(flag.Id);
    }

    [Fact]
    public async Task GetAsync_WhenMissing_ReturnsNotFound()
    {
        var result = await _sut.GetAsync(Guid.NewGuid(), _ct);

        result.Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    // ---- Create ----------------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_WithInvalidRequest_ReturnsValidationErrorAndDoesNotPersist()
    {
        var result = await _sut.CreateAsync(TestData.CreateRequest(key: "Not Valid"), _ct);

        result.Error!.Type.ShouldBe(ErrorType.Validation);
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateAsync_WhenKeyExistsInSameEnvironment_ReturnsConflict()
    {
        _repository.GetByKeyAsync("new-checkout", FlagEnvironment.Development, _ct).Returns(TestData.Flag());

        var result = await _sut.CreateAsync(TestData.CreateRequest(), _ct);

        result.Error.ShouldBe(FeatureFlagErrors.DuplicateKey("new-checkout", FlagEnvironment.Development));
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsNormalizedFlagWithTimestamps()
    {
        var request = TestData.CreateRequest(name: "  New checkout  ", description: "   ", rolloutPercentage: 40);

        var result = await _sut.CreateAsync(request, _ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe("New checkout");
        result.Value.Description.ShouldBeNull();
        result.Value.RolloutPercentage.ShouldBe(40);
        result.Value.CreatedAt.ShouldBe(TestData.Now);
        result.Value.UpdatedAt.ShouldBe(TestData.Now);
        await _repository.Received(1).AddAsync(
            Arg.Is<FeatureFlag>(f => f.Id == result.Value.Id && f.Key == "new-checkout" && f.Name == "New checkout"),
            _ct);
    }

    [Fact]
    public async Task CreateAsync_EnabledInProductionWithoutStagingFlag_IsRejected()
    {
        var result = await _sut.CreateAsync(TestData.CreateRequest(environment: FlagEnvironment.Production), _ct);

        result.Error.ShouldBe(FeatureFlagErrors.PromotionRequired("new-checkout"));
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateAsync_EnabledInProductionWhileStagingIsDisabled_IsRejected()
    {
        _repository.GetByKeyAsync("new-checkout", FlagEnvironment.Staging, _ct)
            .Returns(TestData.Flag(environment: FlagEnvironment.Staging, isEnabled: false));

        var result = await _sut.CreateAsync(TestData.CreateRequest(environment: FlagEnvironment.Production), _ct);

        result.Error!.Code.ShouldBe("flag.promotion_required");
    }

    [Fact]
    public async Task CreateAsync_EnabledInProductionWhenStagingIsEnabled_Succeeds()
    {
        _repository.GetByKeyAsync("new-checkout", FlagEnvironment.Staging, _ct)
            .Returns(TestData.Flag(environment: FlagEnvironment.Staging, isEnabled: true));

        var result = await _sut.CreateAsync(TestData.CreateRequest(environment: FlagEnvironment.Production), _ct);

        result.IsSuccess.ShouldBeTrue();
        await _repository.Received(1).AddAsync(Arg.Any<FeatureFlag>(), _ct);
    }

    [Fact]
    public async Task CreateAsync_DisabledInProduction_DoesNotRequireStaging()
    {
        var result = await _sut.CreateAsync(
            TestData.CreateRequest(environment: FlagEnvironment.Production, isEnabled: false), _ct);

        result.IsSuccess.ShouldBeTrue();
        await _repository.DidNotReceive().GetByKeyAsync(Arg.Any<string>(), FlagEnvironment.Staging, Arg.Any<CancellationToken>());
    }

    // ---- Update ----------------------------------------------------------------------------

    [Fact]
    public async Task UpdateAsync_WithInvalidRequest_ReturnsValidationError()
    {
        var result = await _sut.UpdateAsync(Guid.NewGuid(), TestData.UpdateRequest(name: ""), _ct);

        result.Error!.Type.ShouldBe(ErrorType.Validation);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task UpdateAsync_WhenMissing_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _sut.UpdateAsync(id, TestData.UpdateRequest(), _ct);

        result.Error.ShouldBe(FeatureFlagErrors.NotFound(id));
    }

    [Fact]
    public async Task UpdateAsync_WithValidRequest_AppliesChangesAndBumpsUpdatedAt()
    {
        var flag = TestData.Flag(isEnabled: false, rolloutPercentage: 0);
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);

        var result = await _sut.UpdateAsync(flag.Id, TestData.UpdateRequest(name: " Renamed ", isEnabled: true, rolloutPercentage: 25), _ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe("Renamed");
        result.Value.IsEnabled.ShouldBeTrue();
        result.Value.RolloutPercentage.ShouldBe(25);
        result.Value.UpdatedAt.ShouldBe(TestData.Now);
        result.Value.CreatedAt.ShouldBe(flag.CreatedAt);
        await _repository.Received(1).UpdateAsync(flag, _ct);
    }

    [Fact]
    public async Task UpdateAsync_EnablingProductionFlagWithoutEnabledStaging_IsRejected()
    {
        var flag = TestData.Flag(environment: FlagEnvironment.Production, isEnabled: false);
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);

        var result = await _sut.UpdateAsync(flag.Id, TestData.UpdateRequest(isEnabled: true), _ct);

        result.Error.ShouldBe(FeatureFlagErrors.PromotionRequired(flag.Key));
        flag.IsEnabled.ShouldBeFalse();
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task UpdateAsync_EnablingProductionFlagWithEnabledStaging_Succeeds()
    {
        var flag = TestData.Flag(environment: FlagEnvironment.Production, isEnabled: false);
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);
        _repository.GetByKeyAsync(flag.Key, FlagEnvironment.Staging, _ct)
            .Returns(TestData.Flag(environment: FlagEnvironment.Staging, isEnabled: true));

        var result = await _sut.UpdateAsync(flag.Id, TestData.UpdateRequest(isEnabled: true), _ct);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task UpdateAsync_EditingAlreadyEnabledProductionFlag_DoesNotRecheckStaging()
    {
        var flag = TestData.Flag(environment: FlagEnvironment.Production, isEnabled: true);
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);

        var result = await _sut.UpdateAsync(flag.Id, TestData.UpdateRequest(isEnabled: true, rolloutPercentage: 10), _ct);

        result.IsSuccess.ShouldBeTrue();
        await _repository.DidNotReceive().GetByKeyAsync(Arg.Any<string>(), Arg.Any<FlagEnvironment>(), Arg.Any<CancellationToken>());
    }

    // ---- Delete ----------------------------------------------------------------------------

    [Fact]
    public async Task DeleteAsync_WhenMissing_ReturnsNotFound()
    {
        var result = await _sut.DeleteAsync(Guid.NewGuid(), _ct);

        result.Error!.Type.ShouldBe(ErrorType.NotFound);
        await _repository.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
    }

    [Fact]
    public async Task DeleteAsync_EnabledProductionFlag_IsRejected()
    {
        var flag = TestData.Flag(environment: FlagEnvironment.Production, isEnabled: true);
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);

        var result = await _sut.DeleteAsync(flag.Id, _ct);

        result.Error.ShouldBe(FeatureFlagErrors.EnabledInProduction(flag.Key));
        await _repository.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
    }

    [Theory]
    [InlineData(FlagEnvironment.Development, true)]
    [InlineData(FlagEnvironment.Staging, true)]
    [InlineData(FlagEnvironment.Production, false)]
    public async Task DeleteAsync_AllowedFlag_IsDeleted(FlagEnvironment environment, bool isEnabled)
    {
        var flag = TestData.Flag(environment: environment, isEnabled: isEnabled);
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);
        _repository.DeleteAsync(flag.Id, _ct).Returns(true);

        var result = await _sut.DeleteAsync(flag.Id, _ct);

        result.IsSuccess.ShouldBeTrue();
        await _repository.Received(1).DeleteAsync(flag.Id, _ct);
    }

    [Fact]
    public async Task DeleteAsync_WhenDeletedConcurrently_ReturnsNotFound()
    {
        var flag = TestData.Flag();
        _repository.GetByIdAsync(flag.Id, _ct).Returns(flag);
        _repository.DeleteAsync(flag.Id, _ct).Returns(false);

        var result = await _sut.DeleteAsync(flag.Id, _ct);

        result.Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    // ---- Evaluate --------------------------------------------------------------------------

    [Fact]
    public async Task EvaluateAsync_WhenFlagMissing_ReturnsNotFound()
    {
        var result = await _sut.EvaluateAsync("unknown-flag", FlagEnvironment.Production, "user-1", _ct);

        result.Error.ShouldBe(FeatureFlagErrors.KeyNotFound("unknown-flag", FlagEnvironment.Production));
    }

    [Theory]
    [InlineData(true, 100, true)]
    [InlineData(false, 100, false)]
    [InlineData(true, 0, false)]
    public async Task EvaluateAsync_ReturnsEvaluatorDecision(bool isEnabled, int rollout, bool expected)
    {
        var flag = TestData.Flag(isEnabled: isEnabled, rolloutPercentage: rollout);
        _repository.GetByKeyAsync(flag.Key, flag.Environment, _ct).Returns(flag);

        var result = await _sut.EvaluateAsync(flag.Key, flag.Environment, "user-1", _ct);

        result.Value.ShouldBe(new FlagEvaluationDto(flag.Key, flag.Environment, "user-1", expected));
    }
}
