using FeatureFlags.Application.Abstractions;

namespace FeatureFlags.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher(int iterations = Pbkdf2PasswordHasher.DefaultIterations) : IPasswordHasher
{
    public const int DefaultIterations = 600_000;

    private readonly int _iterations = iterations;

    public string Hash(string password) => throw new NotImplementedException();

    public bool Verify(string password, string passwordHash) => throw new NotImplementedException();
}
