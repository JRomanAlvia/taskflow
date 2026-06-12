using FluentAssertions;
using TaskFlow.Application;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public class UserRepositoryTests
{
    private readonly UserRepository _repository;

    public UserRepositoryTests(PostgresFixture fixture)
    {
        _repository = new UserRepository(fixture.DataSource);
    }

    [Fact]
    public async Task Add_then_get_by_username_round_trips_every_field()
    {
        // timestamptz stores microseconds, so a microsecond-precision value round-trips exactly.
        var createdAt = DateTimeOffset.Parse("2026-06-12T08:15:30.123456+00:00");
        var user = User.Rehydrate(Guid.NewGuid(), UniqueUsername(), "$2b$12$hash-value", createdAt);

        await _repository.AddAsync(user, CancellationToken.None);
        var found = await _repository.GetByUsernameAsync(user.Username, CancellationToken.None);

        found.Should().NotBeNull();
        found!.Id.Should().Be(user.Id);
        found.Username.Should().Be(user.Username);
        found.PasswordHash.Should().Be(user.PasswordHash);
        found.CreatedAt.Should().Be(createdAt);
        found.CreatedAt.Offset.Should().Be(TimeSpan.Zero, "Npgsql returns timestamptz values as UTC");
    }

    [Fact]
    public async Task Add_then_get_by_id_round_trips()
    {
        var user = NewUser();

        await _repository.AddAsync(user, CancellationToken.None);
        var found = await _repository.GetByIdAsync(user.Id, CancellationToken.None);

        found.Should().NotBeNull();
        found!.Id.Should().Be(user.Id);
        found.Username.Should().Be(user.Username);
    }

    [Fact]
    public async Task Get_by_username_returns_null_for_unknown_username()
    {
        var found = await _repository.GetByUsernameAsync(UniqueUsername(), CancellationToken.None);

        found.Should().BeNull();
    }

    [Fact]
    public async Task Get_by_id_returns_null_for_unknown_id()
    {
        var found = await _repository.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        found.Should().BeNull();
    }

    [Fact]
    public async Task Add_with_duplicate_username_throws_ConflictException()
    {
        var username = UniqueUsername();
        var first = User.Create(username, "hash-1", DateTimeOffset.UtcNow);
        var second = User.Create(username, "hash-2", DateTimeOffset.UtcNow);
        await _repository.AddAsync(first, CancellationToken.None);

        var act = () => _repository.AddAsync(second, CancellationToken.None);

        // Proven against the real unique index: SQLSTATE 23505 maps to the Application exception.
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage($"*{username}*");
    }

    private static User NewUser() => User.Create(UniqueUsername(), "hash", DateTimeOffset.UtcNow);

    private static string UniqueUsername() => $"user-{Guid.NewGuid():N}";
}
