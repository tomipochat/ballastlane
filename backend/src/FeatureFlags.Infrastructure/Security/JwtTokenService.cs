using FeatureFlags.Application.Abstractions;
using FeatureFlags.Domain.Users;
using Microsoft.Extensions.Options;

namespace FeatureFlags.Infrastructure.Security;

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    private readonly JwtOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;

    public AccessToken CreateToken(User user) => throw new NotImplementedException();
}
