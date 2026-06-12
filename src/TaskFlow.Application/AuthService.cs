using TaskFlow.Domain;

namespace TaskFlow.Application;

/// <summary>
/// Authentication use cases: register, login, and current-user lookup. Throws
/// <see cref="ValidationException"/> for invalid input, <see cref="ConflictException"/>
/// for a taken username, <see cref="UnauthorizedException"/> for failed credentials
/// (generic by contract), and <see cref="NotFoundException"/> for a missing user id.
/// </summary>
public sealed class AuthService
{
    private const int MinPasswordLength = 8;

    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _clock;

    public AuthService(
        IUserRepository repository, IPasswordHasher hasher, ITokenService tokenService, TimeProvider clock)
    {
        _repository = repository;
        _hasher = hasher;
        _tokenService = tokenService;
        _clock = clock;
    }

    public async Task<User> RegisterAsync(string username, string password, CancellationToken cancellationToken)
    {
        ValidateCredentials(username, password, MinPasswordLength);

        var trimmedUsername = username.Trim();
        var existing = await _repository.GetByUsernameAsync(trimmedUsername, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException($"Username '{trimmedUsername}' is already taken.");
        }

        var user = User.Create(trimmedUsername, _hasher.Hash(password), _clock.GetUtcNow());
        await _repository.AddAsync(user, cancellationToken);
        return user;
    }

    public async Task<string> LoginAsync(string username, string password, CancellationToken cancellationToken)
    {
        // Emptiness checks are not an authentication verdict, so a 400 here is fine;
        // the registration-only password policy must not be re-checked on login.
        ValidateCredentials(username, password, minPasswordLength: null);

        var user = await _repository.GetByUsernameAsync(username.Trim(), cancellationToken);
        if (user is null)
        {
            // Burn one BCrypt computation so an unknown username takes roughly as long
            // as a wrong password, blunting username enumeration via response timing.
            _hasher.Hash(password);
            throw InvalidCredentials();
        }

        if (!_hasher.Verify(password, user.PasswordHash))
        {
            throw InvalidCredentials();
        }

        return _tokenService.CreateToken(user);
    }

    public async Task<User> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId}' was not found.");
    }

    /// <summary>
    /// Rejects invalid input before any port call. The password length policy applies
    /// to registration only; login validates mere presence.
    /// </summary>
    private static void ValidateCredentials(string? username, string? password, int? minPasswordLength)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(username))
        {
            errors["username"] = ["Username is required."];
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            errors["password"] = ["Password is required."];
        }
        else if (minPasswordLength is int min && password.Length < min)
        {
            errors["password"] = [$"Password must be at least {min} characters long."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static UnauthorizedException InvalidCredentials()
    {
        return new UnauthorizedException("Invalid username or password.");
    }
}
