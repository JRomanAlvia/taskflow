# Contracts (Shared Memory)

The single source of truth for the API surface, DTO shapes, and shared port interfaces. Backend and frontend both work against this. Any change here is a reviewed event — update this file and notify the Product Owner before adopting it on either side.

## Data model

**users:** `id` (uuid, PK), `username` (text, unique, not null), `password_hash` (text, not null), `created_at` (timestamptz).

**tasks:** `id` (uuid, PK), `user_id` (uuid, FK → users.id), `title` (text, not null), `description` (text, nullable), `status` (text: `Pending` | `InProgress` | `Done`), `due_date` (timestamptz, nullable), `created_at` (timestamptz), `updated_at` (timestamptz).

## Auth API

| Verb | Route | Auth | Body / params | Returns |
|---|---|---|---|---|
| POST | `/api/auth/register` | Public | `{ username, password }` | 201 + user id, or 400/409 (see password policy below) |
| POST | `/api/auth/login` | Public | `{ username, password }` | 200 + `{ token }`, or 401 (generic) |
| GET | `/api/auth/me` | Protected | — | 200 + current user profile, or 401 |

**Password policy (added by unit 3.2, PO-acked):** registration requires a password of **at least 8 characters** (and non-whitespace); no other composition rules (YAGNI — the seeded demo password `Demo123!` is exactly 8). Violations are a 400 validation error keyed `"password"`. **Login does not re-check the length** — a short password at login is a generic 401, never a 400, so the policy leaks nothing to attackers. Frontend mirrors the 8-char minimum on the register form only.

## Tasks API (all protected, scoped to the current user)

| Verb | Route | Body / params | Returns |
|---|---|---|---|
| GET | `/api/tasks` | — | 200 + task list |
| GET | `/api/tasks/{id}` | `id` | 200 + task, or 404 |
| POST | `/api/tasks` | `{ title, description?, status, dueDate? }` | 201 + created task, or 400 |
| PUT | `/api/tasks/{id}` | `id`, `{ title, description?, status, dueDate? }` | 200 + updated task, or 400/404 |
| DELETE | `/api/tasks/{id}` | `id` | 204, or 404 |

Status codes: 200/201/204 on success; 400 (validation), 401 (unauthenticated), 404 (missing or not owned). Cross-user access returns 404, not 403.

## Port interfaces (defined in Application, implemented in Infrastructure)

- `ITaskRepository` — concrete signatures fixed by unit 3.1 (return-type clarification only; method set unchanged):
  - `Task<TaskItem?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct)` — null = missing or not owned.
  - `Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken ct)`
  - `Task AddAsync(TaskItem task, CancellationToken ct)`
  - `Task UpdateAsync(TaskItem task, CancellationToken ct)` — the service fetches the user-scoped entity first, so not-found is handled before this call.
  - `Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct)` — false = missing or not owned (maps to 404).
- `IUserRepository` — concrete signatures fixed by unit 3.2:
  - `Task<User?> GetByUsernameAsync(string username, CancellationToken ct)` — null = no such user.
  - `Task<User?> GetByIdAsync(Guid id, CancellationToken ct)` — added by unit 3.2 (PO-acked): `/api/auth/me` needs a by-id lookup for the user resolved from the JWT.
  - `Task AddAsync(User user, CancellationToken ct)`
- `IPasswordHasher` — `string Hash(string password)`, `bool Verify(string password, string passwordHash)`. Synchronous by design: BCrypt is CPU-bound, so async signatures would only fake asynchrony.
- `ITokenService` — `string CreateToken(User user)`.

## JWT token shape (fixed by unit 4.2; Web binds and validates against this)

- HS256, signing key ≥ 32 UTF-8 bytes from configuration section `Jwt` → `JwtOptions { Issuer, Audience, SigningKey, ExpiryMinutes }` (never in source).
- Claims: `sub` = user id (Guid string), `unique_name` = username (JwtBearer default inbound mapping → `User.Identity.Name`), plus `iss`/`aud`/`exp`/`iat`/`nbf` from the injected `TimeProvider`.
- Phase 5 note: keep JwtBearer's transitive Microsoft.IdentityModel.* aligned with 8.19.1; controllers read the user id from `sub`/`ClaimTypes.NameIdentifier`.

## Web response and error shapes (added by unit 5, PO-acked; all six decisions ruled APPROVED by quality review)

Concrete JSON shapes implemented by the Web layer where the API table was silent:

- **Success bodies:** register → 201 `{ id }` (no Location header; the contract defines no canonical user URL); login → 200 `{ token }`; me → 200 `{ id, username, createdAt }`; task → `{ id, title, description, status, dueDate, createdAt, updatedAt }` with `status` as the contract string (JsonStringEnumConverter) and timestamps as ISO-8601 with offset. POST `/api/tasks` 201 carries a `Location: /api/tasks/{id}` header.
- **Error bodies are RFC 7807 ProblemDetails.** `ValidationException` → 400 with the `errors` dictionary (camelCase keys from Application, e.g. `"title"`). Model-binding failures (malformed JSON, unknown `status` string, bad dates) → 400 in MVC's default ValidationProblemDetails — same `errors` shape, but keys are JSON-path style (e.g. `$.status`); accepted as-is per KISS. 401/404/409 from Application exceptions → ProblemDetails with `detail` = the exception's generic message. Missing/invalid bearer token → **401 with an empty body** (JwtBearer challenge, no redirect). Unknown exceptions → opaque 500 ProblemDetails, no internals.
- **Missing `status` in a task body** is reported as the Application's single 400 `"status"` validation error (the request DTO maps an absent status to an out-of-range enum value, deliberately indistinguishable from an invalid one).
- **Config surface:** `ConnectionStrings:TaskFlow`; `Jwt` section (per JWT token shape above, bound lazily and fail-fast validated at startup); `Cors:AllowedOrigins` string array (dev: `http://localhost:4200`) behind a named policy, any header/method, no credentials (bearer tokens travel in headers). HSTS + HTTPS redirection apply only outside Development.
- `appsettings.Development.json` carries a clearly-labelled dev-only JWT signing key so `dotnet run` works locally; `appsettings.json` ships an empty key and the host refuses to start without one. Production keys come from `Jwt__SigningKey` / user-secrets. NOTE (PO decision): the file is gitignored and stays untracked — a fresh clone must provide the key (README documents this in Phase 7; docker-compose will inject `Jwt__SigningKey` for the packaged stack).

## API explorer (additive doc surface; no existing endpoint contract changed)

Interactive OpenAPI documentation, added post-handoff for the demo (built-in `Microsoft.AspNetCore.OpenApi` + `Scalar.AspNetCore`):

- **Routes:** `GET /openapi/v1.json` (the OpenAPI 3 document) and `/scalar` (the interactive Scalar UI, self-hosted bundle — renders offline). Served on the API host (in the packaged stack, the API's published port → `http://localhost:5287/scalar`).
- **Auth in the doc:** an HTTP `Bearer`/`JWT` security scheme is declared and required document-wide; the public operations (`register`, `login`) are explicitly marked open (`security: []`, driven off `[AllowAnonymous]`/absence-of-`[Authorize]`), so the doc matches runtime. Demo flow: call `login` → copy `token` → Authorize → call the protected endpoints.
- **Exposure:** intentionally enabled in all environments (incl. the Production container) so the demo works at one URL; a real production deployment would gate or protect these routes. Recorded as a deliberate choice.
- The endpoint set, request/response bodies, and status codes are unchanged — these additions only describe existing behaviour and add `[ProducesResponseType]`/summary metadata.
