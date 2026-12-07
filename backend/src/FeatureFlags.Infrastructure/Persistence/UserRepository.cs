using FeatureFlags.Application.Abstractions;
using FeatureFlags.Domain.Users;

namespace FeatureFlags.Infrastructure.Persistence;

public sealed class UserRepository(ISqliteConnectionFactory connectionFactory) : IUserRepository
{
    private readonly ISqliteConnectionFactory _connectionFactory = connectionFactory;

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task AddAsync(User user, CancellationToken cancellationToken) => throw new NotImplementedException();
}
