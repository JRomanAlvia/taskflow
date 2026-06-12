using FluentAssertions;
using NSubstitute;
using TaskFlow.Domain;

namespace TaskFlow.Application.Tests;

public class AuthServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 12, 9, 30, 0, TimeSpan.Zero);

    private readonly CancellationToken _ct = new CancellationTokenSource().Token;
    private readonly IUserRepository _repository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(Now);
        _service = new AuthService(_repository, _hasher, _tokenService, clock);
    }

    private static User ExistingUser(string username = "alice", string passwordHash = "stored-hash") =>
        User.Rehydrate(Guid.NewGuid(), username, passwordHash, Now.AddDays(-30));

    // ---- Register ----

    [Fact]
    public async Task RegisterAsync_hashes_the_password_and_persists_the_new_user()
    {
        _repository.GetByUsernameAsync("alice", _ct).Returns((User?)null);
        _hasher.Hash("Sup3rSecret!").Returns("hashed-value");

        var result = await _service.RegisterAsync("  alice  ", "Sup3rSecret!", _ct);

        result.Username.Should().Be("alice", "the service must store the trimmed username");
        result.PasswordHash.Should().Be("hashed-value");
        result.CreatedAt.Should().Be(Now);
        _hasher.Received(1).Hash("Sup3rSecret!");
        await _repository.Received(1).GetByUsernameAsync("alice", _ct);
        await _repository.Received(1).AddAsync(result, _ct);
    }

    [Fact]
    public async Task RegisterAsync_with_a_taken_username_throws_conflict_and_does_not_persist()
    {
        _repository.GetByUsernameAsync("alice", _ct).Returns(ExistingUser());

        var act = () => _service.RegisterAsync("alice", "Sup3rSecret!", _ct);

        await act.Should().ThrowAsync<ConflictException>();
        _hasher.DidNotReceiveWithAnyArgs().Hash(default!);
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegisterAsync_with_a_missing_username_throws_a_validation_error_without_touching_any_port(string? username)
    {
        var act = () => _service.RegisterAsync(username!, "Sup3rSecret!", _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey("username");
        AssertNoPortCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Shor7!")]
    public async Task RegisterAsync_with_a_missing_or_short_password_throws_a_validation_error_without_touching_any_port(string? password)
    {
        var act = () => _service.RegisterAsync("alice", password!, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey("password");
        AssertNoPortCalls();
    }

    [Fact]
    public async Task RegisterAsync_reports_all_invalid_fields_in_a_single_error()
    {
        var act = () => _service.RegisterAsync(" ", "short", _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKeys("username", "password");
    }

    // ---- Login ----

    [Fact]
    public async Task LoginAsync_returns_a_token_for_valid_credentials()
    {
        var user = ExistingUser();
        _repository.GetByUsernameAsync("alice", _ct).Returns(user);
        _hasher.Verify("Sup3rSecret!", "stored-hash").Returns(true);
        _tokenService.CreateToken(user).Returns("jwt-token");

        var token = await _service.LoginAsync("alice", "Sup3rSecret!", _ct);

        token.Should().Be("jwt-token");
        _hasher.Received(1).Verify("Sup3rSecret!", "stored-hash");
        _tokenService.Received(1).CreateToken(user);
    }

    [Fact]
    public async Task LoginAsync_with_an_unknown_username_throws_unauthorized_and_issues_no_token()
    {
        _repository.GetByUsernameAsync("ghost", _ct).Returns((User?)null);

        var act = () => _service.LoginAsync("ghost", "Sup3rSecret!", _ct);

        await act.Should().ThrowAsync<UnauthorizedException>();
        _tokenService.DidNotReceiveWithAnyArgs().CreateToken(default!);
    }

    [Fact]
    public async Task LoginAsync_with_an_unknown_username_still_performs_hashing_work_to_blunt_timing_probes()
    {
        _repository.GetByUsernameAsync("ghost", _ct).Returns((User?)null);

        var act = () => _service.LoginAsync("ghost", "Sup3rSecret!", _ct);

        await act.Should().ThrowAsync<UnauthorizedException>();
        _hasher.Received(1).Hash("Sup3rSecret!");
    }

    [Fact]
    public async Task LoginAsync_with_a_wrong_password_throws_unauthorized_and_issues_no_token()
    {
        var user = ExistingUser();
        _repository.GetByUsernameAsync("alice", _ct).Returns(user);
        _hasher.Verify("wrong-password", "stored-hash").Returns(false);

        var act = () => _service.LoginAsync("alice", "wrong-password", _ct);

        await act.Should().ThrowAsync<UnauthorizedException>();
        _tokenService.DidNotReceiveWithAnyArgs().CreateToken(default!);
    }

    [Fact]
    public async Task LoginAsync_failures_are_indistinguishable_between_unknown_user_and_wrong_password()
    {
        _repository.GetByUsernameAsync("ghost", _ct).Returns((User?)null);
        _repository.GetByUsernameAsync("alice", _ct).Returns(ExistingUser());
        _hasher.Verify("wrong-password", "stored-hash").Returns(false);

        var unknownUser = await CaptureLoginFailure("ghost", "wrong-password");
        var wrongPassword = await CaptureLoginFailure("alice", "wrong-password");

        unknownUser.Should().BeOfType(wrongPassword.GetType());
        unknownUser.Message.Should().Be(wrongPassword.Message);
    }

    [Fact]
    public async Task LoginAsync_with_a_short_but_present_password_is_an_authentication_failure_not_a_validation_error()
    {
        // The 8-character minimum is a registration policy; login must not reveal it.
        var user = ExistingUser();
        _repository.GetByUsernameAsync("alice", _ct).Returns(user);
        _hasher.Verify("short", "stored-hash").Returns(false);

        var act = () => _service.LoginAsync("alice", "short", _ct);

        await act.Should().ThrowAsync<UnauthorizedException>();
        _hasher.Received(1).Verify("short", "stored-hash");
    }

    [Theory]
    [InlineData(null, "Sup3rSecret!", "username")]
    [InlineData("", "Sup3rSecret!", "username")]
    [InlineData("   ", "Sup3rSecret!", "username")]
    [InlineData("alice", null, "password")]
    [InlineData("alice", "", "password")]
    [InlineData("alice", "   ", "password")]
    public async Task LoginAsync_with_a_missing_field_throws_a_validation_error_without_touching_any_port(
        string? username, string? password, string expectedKey)
    {
        var act = () => _service.LoginAsync(username!, password!, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey(expectedKey);
        AssertNoPortCalls();
    }

    // ---- Current user ----

    [Fact]
    public async Task GetCurrentUserAsync_returns_the_user_for_the_id_resolved_from_the_token()
    {
        var user = ExistingUser();
        _repository.GetByIdAsync(user.Id, _ct).Returns(user);

        var result = await _service.GetCurrentUserAsync(user.Id, _ct);

        result.Should().BeSameAs(user);
        await _repository.Received(1).GetByIdAsync(user.Id, _ct);
    }

    [Fact]
    public async Task GetCurrentUserAsync_throws_not_found_when_the_user_does_not_exist()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _ct).Returns((User?)null);

        var act = () => _service.GetCurrentUserAsync(id, _ct);

        await act.Should().ThrowAsync<NotFoundException>();
        await _repository.Received(1).GetByIdAsync(id, _ct);
    }

    private async Task<Exception> CaptureLoginFailure(string username, string password)
    {
        var act = () => _service.LoginAsync(username, password, _ct);
        return (await act.Should().ThrowAsync<Exception>()).Which;
    }

    private void AssertNoPortCalls()
    {
        _repository.ReceivedCalls().Should().BeEmpty();
        _hasher.ReceivedCalls().Should().BeEmpty();
        _tokenService.ReceivedCalls().Should().BeEmpty();
    }
}
