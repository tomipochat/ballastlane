using System.Text;
using FeatureFlags.Domain.Users;
using FeatureFlags.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FeatureFlags.Infrastructure.Tests.Security;

public class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private readonly JwtOptions _options = new()
    {
        Issuer = "feature-flags-tests",
        Audience = "feature-flags-tests",
        SigningKey = "test-signing-key-that-is-at-least-32-bytes-long!",
        ExpiryMinutes = 30,
    };

    private readonly User _user = new(Guid.CreateVersion7(), "demo", "demo@example.com", "hash", Now);

    [Fact]
    public void CreateToken_ExpiresAfterConfiguredMinutes()
    {
        var token = CreateSut().CreateToken(_user);

        token.ExpiresAt.ShouldBe(Now.AddMinutes(30));
    }

    [Fact]
    public async Task CreateToken_ProducesSignedTokenWithUserClaims()
    {
        var token = CreateSut().CreateToken(_user);

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
        });

        validation.IsValid.ShouldBeTrue(validation.Exception?.Message);
        validation.Claims[JwtRegisteredClaimNames.Sub].ShouldBe(_user.Id.ToString());
        validation.Claims[JwtRegisteredClaimNames.UniqueName].ShouldBe("demo");
        validation.Claims[JwtRegisteredClaimNames.Email].ShouldBe("demo@example.com");
        validation.Claims.ShouldContainKey(JwtRegisteredClaimNames.Jti);
    }

    [Fact]
    public async Task CreateToken_IsRejectedWithDifferentKey()
    {
        var token = CreateSut().CreateToken(_user);

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-completely-different-key-of-32-bytes-or-more")),
        });

        validation.IsValid.ShouldBeFalse();
    }

    private JwtTokenService CreateSut() => new(Options.Create(_options), new FakeTimeProvider(Now));
}
