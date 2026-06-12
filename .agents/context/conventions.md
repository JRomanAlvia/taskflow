# Conventions (Shared Memory)

Coding standards and ways of working that all agents follow.

## Code style

- C#: standard .NET naming (PascalCase types/methods, camelCase locals, `_camelCase` private fields). Prefer immutable domain objects with behaviour over anemic data bags. `async`/`await` throughout the data and API layers, with `CancellationToken` passed through.
- Angular: standalone components and signals; typed HTTP services; components do not call HTTP directly; small focused components.
- Keep methods short and single-purpose. Remove dead and commented-out code.

## Architecture rules

- Dependencies point inward only. Application references only Domain and its own interfaces. Infrastructure and Web reference inward; nothing references Web.
- No Entity Framework, Dapper, or Mediator. Data access is raw, parameterised Npgsql. Use cases are plain injectable services.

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
