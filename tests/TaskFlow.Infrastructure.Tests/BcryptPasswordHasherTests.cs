using FluentAssertions;

namespace TaskFlow.Infrastructure.Tests;

/// <summary>
/// Pure unit tests for the BCrypt hasher — no Postgres fixture or Docker required.
/// </summary>
public class BcryptPasswordHasherTests
{
    private const string DemoPassword = "Demo123!";

    // The exact hash seeded for user1..user9 in db/init/02-seed.sql. Verifying it here
    // pins compatibility between the seeded demo accounts and the runtime verifier.
    private const string SeedHash = "$2b$12$8JjzVmdstRLQhka.S2yRleQ6I/yu3DJuy8LDVJOmgg60pWMaZW8tu";

    private readonly BcryptPasswordHasher _hasher = new();

    [Fact]
    public void Hash_produces_a_bcrypt_hash_with_work_factor_12()
    {
        var hash = _hasher.Hash(DemoPassword);

        hash.Should().MatchRegex(@"^\$2[ab]\$12\$", "the work factor must match the cost-12 seed hashes");
    }

    [Fact]
    public void Verify_accepts_the_password_a_hash_was_created_from()
    {
        var hash = _hasher.Hash(DemoPassword);

        _hasher.Verify(DemoPassword, hash).Should().BeTrue();
    }

    [Fact]
    public void Verify_rejects_a_wrong_password()
    {
        var hash = _hasher.Hash(DemoPassword);

        _hasher.Verify("Demo123?", hash).Should().BeFalse();
    }

    [Fact]
    public void Verify_rejects_a_case_variant_of_the_password()
    {
        var hash = _hasher.Hash(DemoPassword);

        _hasher.Verify("demo123!", hash).Should().BeFalse();
    }

    [Fact]
    public void Hashing_the_same_password_twice_produces_different_hashes()
    {
        var first = _hasher.Hash(DemoPassword);
        var second = _hasher.Hash(DemoPassword);

        first.Should().NotBe(second, "each hash must carry a fresh salt");
    }

    [Fact]
    public void Verify_accepts_the_seeded_demo_hash_against_the_demo_password()
    {
        _hasher.Verify(DemoPassword, SeedHash).Should().BeTrue();
    }

    [Fact]
    public void Verify_rejects_a_wrong_password_against_the_seeded_demo_hash()
    {
        _hasher.Verify("WrongPassword!", SeedHash).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-bcrypt-hash")]
    [InlineData("$2b$12$truncated")]
    [InlineData("$9z$12$8JjzVmdstRLQhka.S2yRleQ6I/yu3DJuy8LDVJOmgg60pWMaZW8tu")]
    public void Verify_returns_false_for_a_malformed_stored_hash(string storedHash)
    {
        // A corrupt stored hash is an authentication failure, not a server fault:
        // login must answer a generic 401, never a 500.
        _hasher.Verify(DemoPassword, storedHash).Should().BeFalse();
    }

    [Fact]
    public void Verify_throws_for_a_null_password()
    {
        // A null argument is a programming error and must surface, not be
        // swallowed into false by the malformed-hash catch.
        var act = () => _hasher.Verify(null!, SeedHash);

        act.Should().ThrowExactly<ArgumentNullException>();
    }

    [Fact]
    public void Verify_throws_for_a_null_stored_hash()
    {
        var act = () => _hasher.Verify(DemoPassword, null!);

        act.Should().ThrowExactly<ArgumentNullException>();
    }
}
