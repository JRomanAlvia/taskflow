# Conventions (Shared Memory)

Coding standards and ways of working that all agents follow.

## Code style

- C#: standard .NET naming (PascalCase types/methods, camelCase locals, `_camelCase` private fields). Prefer immutable domain objects with behaviour over anemic data bags. `async`/`await` throughout the data and API layers, with `CancellationToken` passed through.
- Angular: standalone components and signals; typed HTTP services; components do not call HTTP directly; small focused components.
- Keep methods short and single-purpose. Remove dead and commented-out code.

## Architecture rules

- Dependencies point inward only. Application references only Domain and its own interfaces. Infrastructure and Web reference inward; nothing references Web.
- No Entity Framework, Dapper, or Mediator. Data access is raw, parameterised Npgsql. Use cases are plain injectable services.

## Application layer (precedent set by unit 3.1 — task CRUD; 3.2 and the Web layer follow it)

- **Service shape:** one plain injectable service per aggregate (e.g. `TaskService`), constructor-injected ports, no Mediator. Every method on a **user-scoped resource service** takes the current `userId` (from the JWT, resolved by Web) and a `CancellationToken` as the last parameter. Pre-authentication operations (register, login) are the exception — they take no `userId`; the current-user lookup (`/api/auth/me`) takes the id resolved from the token.
- **Error model:** Application-defined exceptions, mapped by the Web layer to status codes:
  - `ValidationException` (carries `IReadOnlyDictionary<string, string[]> Errors`, keyed by the **camelCase API field name**, e.g. `"title"`) → 400. All invalid fields are reported in a single throw.
  - `NotFoundException` (message only) → 404. Per the contract, "not owned by the caller" is deliberately indistinguishable from "missing" — repository reads/deletes are userId-scoped, so the service never knows the difference.
  - `ConflictException` (message only) → 409. Added by unit 3.2 for username-already-taken on register.
  - `UnauthorizedException` (message only) → 401. Added by unit 3.2 for failed login credentials. The message is generic ("Invalid username or password.") and identical for unknown-user and wrong-password, per the contract's generic-401 mandate. (Missing/empty fields on login are still a 400 `ValidationException` — emptiness is not an authentication verdict.)
  - Services validate input **before** calling Domain factories or the repository, so Domain `ArgumentException`s never leak for user input; an `ArgumentException` escaping Application is a programming error (500), not a user error.
- **Clock:** inject the in-box abstract `TimeProvider` and call `GetUtcNow()` for timestamps (Domain takes timestamps as parameters). No custom IClock. In tests, substitute it with NSubstitute (`Substitute.For<TimeProvider>()` + stub `GetUtcNow()`); no extra package.
- **DTO boundary:** inputs are small command records defined in Application (e.g. `TaskWriteCommand(Title, Description?, Status, DueDate?)` — shared by create and full-replace update since the contract gives them the same body). Exception (3.2): pre-auth operations take raw `(string username, string password)` parameters — a record wrapping two strings adds nothing (KISS). Outputs are Domain entities; the Web layer shapes JSON DTOs.
- **Validation limits:** no max-length limits on title/description — the contract is silent and the DB columns are `text` (YAGNI). Revisit only if the contract gains limits.

## Testing

- Test-first. Write a failing test, make it pass, refactor.
- Unit-test Domain and Application with substituted dependencies (NSubstitute) and FluentAssertions.
- Integration-test repositories against real PostgreSQL via Testcontainers.
- Tests must exercise real behaviour, not trivia.

## Commits

- Commit only functional, reviewed units of work. Never commit empty or non-functional scaffolding on its own; fold it into the first functional unit that uses it.
- Commit only after both the Code Quality Reviewer and the Verification Agent have approved and the Product Owner has accepted.
- Use Conventional Commits: `feat:`, `fix:`, `test:`, `refactor:`, `chore:`, `docs:`, with a concise description of the functional change.

## Principles

DRY, KISS, YAGNI, SOLID. Prefer the simplest design that meets the requirement. No speculative abstraction.

## Secrets

Never commit secrets. The JWT signing key and database connection string come from configuration / environment variables.

Clarified by Phase 5 review: **clearly-labelled dev-only defaults are not secrets** — the compose Postgres dev credentials and the dev connection string in appsettings.json are acceptable in source because they are valueless outside local dev and labelled as such. Real keys never. `appsettings.Development.json` (local JWT dev key) stays gitignored/untracked; the README documents providing the key, and docker-compose injects `Jwt__SigningKey` for the packaged stack.
