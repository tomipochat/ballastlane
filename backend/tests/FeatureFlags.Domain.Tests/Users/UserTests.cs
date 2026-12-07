using FeatureFlags.Domain.Users;

namespace FeatureFlags.Domain.Tests.Users;

public class UserTests
{
    [Fact]
    public void Constructor_WithValidArguments_SetsProperties()
    {
        var id = Guid.NewGuid();
        var created = DateTimeOffset.UtcNow;

        var user = new User(id, "demo", "demo@example.com", "hash", created);

        user.Id.ShouldBe(id);
        user.Username.ShouldBe("demo");
        user.Email.ShouldBe("demo@example.com");
        user.PasswordHash.ShouldBe("hash");
        user.CreatedAt.ShouldBe(created);
    }

    [Theory]
    [InlineData("", "demo@example.com", "hash")]
    [InlineData("demo", " ", "hash")]
    [InlineData("demo", "demo@example.com", "")]
    public void Constructor_WithBlankRequiredValue_Throws(string username, string email, string hash) =>
        Should.Throw<ArgumentException>(() => new User(Guid.NewGuid(), username, email, hash, DateTimeOffset.UtcNow));
}
