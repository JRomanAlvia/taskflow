# Contracts (Shared Memory)

The single source of truth for the API surface, DTO shapes, and shared port interfaces. Backend and frontend both work against this. Any change here is a reviewed event — update this file and notify the Product Owner before adopting it on either side.

## Data model

**users:** `id` (uuid, PK), `username` (text, unique, not null), `password_hash` (text, not null), `created_at` (timestamptz).

**tasks:** `id` (uuid, PK), `user_id` (uuid, FK → users.id), `title` (text, not null), `description` (text, nullable), `status` (text: `Pending` | `InProgress` | `Done`), `due_date` (timestamptz, nullable), `created_at` (timestamptz), `updated_at` (timestamptz).

## Auth API

| Verb | Route | Auth | Body / params | Returns |
|---|---|---|---|---|
| POST | `/api/auth/register` | Public | `{ username, password }` | 201 + user id, or 400/409 |
| POST | `/api/auth/login` | Public | `{ username, password }` | 200 + `{ token }`, or 401 (generic) |
| GET | `/api/auth/me` | Protected | — | 200 + current user profile, or 401 |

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
- `IUserRepository` — `GetByUsernameAsync(username, ct)`, `AddAsync(user, ct)`.
- `IPasswordHasher` — `Hash(password)`, `Verify(password, hash)`.
- `ITokenService` — `CreateToken(user)`.
