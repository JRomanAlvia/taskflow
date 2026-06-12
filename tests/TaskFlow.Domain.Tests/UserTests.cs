using FluentAssertions;

namespace TaskFlow.Domain.Tests;

public class UserTests
{
    private const string Hash = "$2a$11$abcdefghijklmnopqrstuv";
    private static readonly DateTimeOffset Timestamp = new(2026, 6, 12, 9, 30, 0, TimeSpan.Zero);

    public class Create
    {
        [Fact]
        public void Sets_all_fields_and_generates_a_non_empty_id()
        {
            var user = User.Create("alice", Hash, Timestamp);

            user.Id.Should().NotBeEmpty();
            user.Username.Should().Be("alice");
            user.PasswordHash.Should().Be(Hash);
            user.CreatedAt.Should().Be(Timestamp);
        }

        [Fact]
        public void Trims_the_username()
        {
            var user = User.Create("  alice  ", Hash, Timestamp);

            user.Username.Should().Be("alice");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Rejects_a_missing_or_whitespace_username(string? username)
        {
            var act = () => User.Create(username!, Hash, Timestamp);

            act.Should().Throw<ArgumentException>().WithParameterName("username");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Rejects_a_missing_or_empty_password_hash(string? passwordHash)
        {
            var act = () => User.Create("alice", passwordHash!, Timestamp);

            act.Should().Throw<ArgumentException>().WithParameterName("passwordHash");
        }
    }

    public class Rehydrate
    {
        [Fact]
        public void Preserves_all_values_verbatim()
        {
            var id = Guid.NewGuid();

            var user = User.Rehydrate(id, "  stored as-is  ", Hash, Timestamp);

            user.Id.Should().Be(id);
            user.Username.Should().Be("  stored as-is  ", "a trusted database row must not be re-normalised");
            user.PasswordHash.Should().Be(Hash);
            user.CreatedAt.Should().Be(Timestamp);
        }
    }
}
