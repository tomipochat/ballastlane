using FeatureFlags.Infrastructure.Security;

namespace FeatureFlags.Infrastructure.Tests.Security;

public class Pbkdf2PasswordHasherTests
{
    // Low iteration count keeps the suite fast; the production default is exercised once below.
    private readonly Pbkdf2PasswordHasher _sut = new(iterations: 1_000);

    [Fact]
    public void Hash_NeverContainsThePlainPassword()
    {
        var hash = _sut.Hash("Sup3rSecret");

        hash.ShouldNotContain("Sup3rSecret");
        hash.ShouldStartWith("PBKDF2-SHA256$1000$");
    }

    [Fact]
    public void Hash_IsSalted_SoSamePasswordHashesDifferently() =>
        _sut.Hash("Sup3rSecret").ShouldNotBe(_sut.Hash("Sup3rSecret"));

    [Fact]
    public void Verify_WithCorrectPassword_ReturnsTrue() =>
        _sut.Verify("Sup3rSecret", _sut.Hash("Sup3rSecret")).ShouldBeTrue();

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse() =>
        _sut.Verify("sup3rsecret", _sut.Hash("Sup3rSecret")).ShouldBeFalse();

    [Fact]
    public void Verify_UsesIterationCountStoredInHash()
    {
        var hashFromOtherSettings = new Pbkdf2PasswordHasher(iterations: 2_000).Hash("Sup3rSecret");

        _sut.Verify("Sup3rSecret", hashFromOtherSettings).ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-text")]
    [InlineData("PBKDF2-SHA256$abc$c2FsdA==$aGFzaA==")]
    [InlineData("PBKDF2-SHA256$1000$not-base64$aGFzaA==")]
    [InlineData("MD5$1000$c2FsdA==$aGFzaA==")]
    public void Verify_WithMalformedHash_ReturnsFalse(string storedHash) =>
        _sut.Verify("Sup3rSecret", storedHash).ShouldBeFalse();

    [Fact]
    public void DefaultIterations_FollowCurrentOwaspGuidance() =>
        new Pbkdf2PasswordHasher().Hash("x1").ShouldStartWith($"PBKDF2-SHA256${Pbkdf2PasswordHasher.DefaultIterations}$");
}
