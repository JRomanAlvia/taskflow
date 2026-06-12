# AI-Assisted Engineering: Orchestration Strategy & GenAI Approach

**Project:** TaskFlow — Task Management Application
**Document purpose:** Describe how generative AI tooling is used to build the project — the multi-agent working model, the prompts, and the controls that keep AI output correct and high quality. This document also serves as the written response to the exercise's Generative AI section.

---

## 1. Working Model in Brief

The project is built with a small team of specialised AI agents coordinated by a Product Owner agent. The Product Owner is the single point of coordination: it decomposes the user story into tasks, assigns them, integrates results, and escalates only decisions that genuinely require a human. Every agent reads from and writes to a shared memory so that context is consistent across the team, and no work is committed until it passes two independent gates — one for code quality and one for factual correctness.

The model is intentionally lean. The number of agents is kept to the minimum that still gives clear separation of responsibility, in keeping with KISS and YAGNI. Adding more agents would add coordination overhead without improving the result for a project of this size.

## 2. Agent Roster

| Agent | Responsibility | Boundaries |
|---|---|---|
| **Product Owner** (orchestrator) | Owns the user story and acceptance criteria. Breaks work into tasks, assigns them, sequences them, integrates results, and curates shared memory. The bridge between all agents and the human. | Does not write production code. Escalates only critical decisions to the human. |
| **Backend Engineer** | Implements the .NET solution under Clean Architecture, test-first: Domain, Application, Infrastructure (raw Npgsql), and API. | Works strictly within the agreed contracts and conventions. Does not alter the public API shape without Product Owner sign-off. |
| **Frontend Engineer** | Implements the Angular application against the approved UI design and the API contract. | Consumes the design reference and contract from shared memory; does not redesign the UI independently. |
| **Code Quality Reviewer** | Reviews every change for readability, structure, DRY/KISS/SOLID adherence, naming, and test sufficiency. Gates commits on quality. | Reviews; does not author features. When it rejects a change it returns specific, actionable findings — what is wrong, where, and what to change — so the implementing agent can fix it without guessing. |
| **Verification Agent** (hallucination guard) | Independently checks correctness: that referenced APIs, packages, methods, and language features actually exist for the targeted versions; that the build passes; that tests pass and genuinely exercise the code; that claims in summaries match the code. | Verifies facts and behaviour, not style. Independent of the Code Quality Reviewer so the two concerns are not conflated. When it rejects, it cites the specific claim or symbol at fault and the evidence, so the fix is targeted. |

The two reviewer roles are deliberately separate. The Code Quality Reviewer answers "is this good code?"; the Verification Agent answers "is this true and does it actually work?". Hallucinations — invented packages, non-existent method overloads, APIs from the wrong framework version — are caught by the second gate even when the code reads cleanly.

## 3. Shared Memory

All agents share a context store kept in the repository under `.agents/context/`. It is the team's communication backbone: agents read it before starting work and append to it when they finish, and the Product Owner curates it. This lets agents stay aligned with the Product Owner and with each other without re-deriving context each time.

| File | Contents |
|---|---|
| `decisions.md` | Confirmed architecture and design decisions (mirrors the ADRs). |
| `contracts.md` | The API contract, DTO shapes, and the port interfaces shared between layers. The single source of truth that keeps backend and frontend in agreement. |
| `conventions.md` | Coding standards, naming, folder layout, commit message format, the DRY/KISS/SOLID expectations. |
| `design.md` | The approved UI design reference: component breakdown, layout, and design tokens produced in the design phase. |
| `state.md` | Current progress: what is done, in progress, and pending, plus the active task owner. |
| `open-questions.md` | Items needing a decision. The Product Owner triages these; only critical ones reach the human. |

Because the contract lives in shared memory, the Backend and Frontend agents can work in parallel against the same agreed interface, and a change to the contract is a visible, reviewable event rather than a silent divergence.

## 4. Coordination & Escalation

The Product Owner is the bridge. The normal flow for a unit of work is:

1. The Product Owner selects the next task from the plan and assigns it to a specialist, pointing it at the relevant shared-memory files.
2. The specialist implements the task test-first and records outcomes and any new questions in shared memory.
3. The Code Quality Reviewer and the Verification Agent review the change independently. Either can send it back with specific, actionable findings — the exact issue, its location, and the change required — recorded in shared memory so the implementing agent can act on them directly and the rework is traceable.
4. Once both gates pass, the Product Owner accepts the work and authorises a commit.
5. The Product Owner escalates to the human only when a decision is genuinely critical — a scope ambiguity, a security-relevant trade-off, or a choice that materially affects architecture. Routine implementation choices are not escalated.

This keeps the human in the loop for what matters while letting the agents resolve ordinary questions among themselves through shared memory.

## 5. Commit Discipline

Commits represent functional, reviewed units of work — never partial scaffolding.

- A file that does nothing yet is not committed on its own. Work is committed when it forms a coherent, working slice (for example, "task creation use case with passing tests").
- A commit is created only after both gates pass and the Product Owner accepts the work.
- Messages follow Conventional Commits (`feat:`, `fix:`, `test:`, `refactor:`, `chore:`), with a concise description of the functional change.
- Because the project is built test-first, the history reads as a sequence of meaningful, green increments — useful evidence of TDD during the code review.

## 6. Engineering Principles Enforced

- **DRY** — shared logic (row mapping, validation, HTTP error handling) lives in one place; repetition is refactored out during review.
- **KISS** — the simplest design that meets the requirement is preferred; no speculative abstraction.
- **YAGNI** — features and layers are added only when a requirement calls for them.
- **SOLID** — dependencies flow through interfaces defined by the Application layer; each class has a single, clear responsibility.

These are enforced by the Code Quality Reviewer gate rather than left to chance.

## 7. UI Design Phase (Claude Design)

Before the frontend is built, the UI is designed in **Claude Design**, Anthropic's prompt-to-prototype tool. A design prompt produces a working, clickable prototype and a small design system (colours, typography, components) on the canvas. The approved result is captured in `design.md` and becomes the reference the Frontend Engineer implements against.

The output of Claude Design is a design reference, not production Angular. The Angular application is written by hand from the reference, reusing the layout, component breakdown, and design tokens. Presenting it this way — design-to-implementation — is the honest and defensible framing: it demonstrates a proper analysis-and-design step ahead of coding, which is the differentiator, rather than claiming generated markup was dropped directly into the app.

---

## 8. Generative AI Section — Exercise Response

The exercise asks for the prompt used to generate a task-management REST API, a representative sample of the output, and an account of how the AI's output was validated, corrected, and hardened. This section answers that directly. Two prompts are presented: the orchestration prompt that drives the whole build, and the Claude Design prompt that drives the UI design phase.

### 8.1 Orchestration Prompt

> **Role.** You are the Product Owner and orchestrator for a small team of specialist engineering agents. Coordinate the team to build a task management application; do not write production code yourself.
>
> **Goal.** Deliver a task management REST API and Angular frontend that lets authenticated users perform CRUD on their own tasks. A task has a title, description, status (`Pending`, `InProgress`, `Done`), and due date, and belongs to a user. Provide user registration and login, with both protected and public endpoints.
>
> **Hard constraints.**
> - .NET 10, ASP.NET Core Web API, PostgreSQL accessed with the raw Npgsql driver.
> - Do not use Entity Framework, Dapper, or any Mediator library.
> - Clean Architecture: Domain, Application, Infrastructure, Web. The Application layer must not depend on Infrastructure or the web framework; it defines interfaces that Infrastructure implements.
> - Test-driven development: write a failing test, make it pass, refactor. Cover Domain, Application, Infrastructure, and API.
> - Authentication via JWT; password hashing via BCrypt. Do not use ASP.NET Core Identity's EF stores.
>
> **Team.** Backend Engineer, Frontend Engineer, Code Quality Reviewer, and Verification Agent. Maintain shared memory under `.agents/context/` (`decisions`, `contracts`, `conventions`, `design`, `state`, `open-questions`). Each agent reads relevant context before acting and records results after.
>
> **Process.** For each unit of work: assign it, have it implemented test-first, then require independent sign-off from both the Code Quality Reviewer (readability, DRY/KISS/SOLID, test sufficiency) and the Verification Agent (APIs and packages actually exist for the stated versions, build passes, tests pass and exercise the code). Only after both pass, authorise a commit. Commit only functional, reviewed units using Conventional Commit messages; never commit empty scaffolding. Escalate to me only decisions that are genuinely critical (scope ambiguity, security trade-offs, architecture-level choices).
>
> **First step.** Produce the API contract and the data model, record them in shared memory, and propose the task breakdown before implementing.

### 8.2 Claude Design Prompt

> Design a clean, responsive UI for a simple task management SPA called TaskFlow. Screens: a login/register screen, and a tasks dashboard. The dashboard shows the signed-in user's tasks as a compact list, each row showing title, status (Pending / In Progress / Done), and due date, with actions to create, edit, and delete a task. Include a create/edit task form with fields for title, description, status, and due date, and inline validation. Optimise for ease of use: the fewest clicks possible (favour inline editing and a single-screen flow over multi-step navigation), a compact layout with reduced white space so tasks are visible without excessive scrolling, and no features beyond what this use case needs. Use a calm, professional palette with clear status colour-coding and good empty/loading states. Produce a small, reusable design system — colours, typography, spacing, and the core components (button, input, select, card, dialog) — so it can be implemented consistently in Angular.

### 8.3 Representative Output Sample

A representative slice of the generated backend (abbreviated). The full solution follows the same patterns across layers.

Domain entity:

```csharp
namespace TaskFlow.Domain;

public enum TaskStatus { Pending, InProgress, Done }

public sealed class TaskItem
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public TaskStatus Status { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }

    public TaskItem(Guid id, Guid userId, string title, string? description,
                    TaskStatus status, DateTimeOffset? dueDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");

        Id = id;
        UserId = userId;
        Title = title;
        Description = description;
        Status = status;
        DueDate = dueDate;
    }
}
```

Application port (interface owned by the business layer):

```csharp
namespace TaskFlow.Application.Abstractions;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct);
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken ct);
    Task AddAsync(TaskItem task, CancellationToken ct);
    Task UpdateAsync(TaskItem task, CancellationToken ct);
    Task DeleteAsync(Guid id, Guid userId, CancellationToken ct);
}
```

Infrastructure implementation with raw Npgsql (excerpt):

```csharp
public sealed class NpgsqlTaskRepository : ITaskRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public NpgsqlTaskRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task AddAsync(TaskItem task, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO tasks (id, user_id, title, description, status, due_date)
            VALUES (@id, @user_id, @title, @description, @status, @due_date)
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", task.Id);
        cmd.Parameters.AddWithValue("user_id", task.UserId);
        cmd.Parameters.AddWithValue("title", task.Title);
        cmd.Parameters.AddWithValue("description", (object?)task.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", task.Status.ToString());
        cmd.Parameters.AddWithValue("due_date", (object?)task.DueDate ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }
}
```

A test written first (Application layer, with the repository mocked):

```csharp
[Fact]
public async Task CreateTask_PersistsTask_ForCurrentUser()
{
    var repo = Substitute.For<ITaskRepository>();
    var sut = new CreateTaskHandler(repo);
    var command = new CreateTaskCommand(UserId: _userId, Title: "Write report",
        Description: null, Status: TaskStatus.Pending, DueDate: null);

    await sut.HandleAsync(command, CancellationToken.None);

    await repo.Received(1).AddAsync(
        Arg.Is<TaskItem>(t => t.Title == "Write report" && t.UserId == _userId),
        Arg.Any<CancellationToken>());
}
```

### 8.4 How AI Suggestions Were Validated

- **Existence checks (anti-hallucination).** The Verification Agent confirms every referenced package, type, and method exists for the targeted versions — for example, that `NpgsqlDataSource.CreateCommand` and raw string literals are valid for the chosen Npgsql and C# versions — rather than trusting that they read plausibly. Anything unconfirmed is flagged and checked against official documentation.
- **Build and test.** Suggestions are accepted only when the solution builds and the tests pass. Repository code is exercised against a real PostgreSQL instance via Testcontainers, so the hand-written SQL is verified against a real database rather than a mock.
- **Constraint compliance.** Each change is checked against the hard constraints: no Entity Framework, Dapper, or Mediator; the Application layer carries no reference to Infrastructure or the web framework.
- **Summary-to-code agreement.** The Verification Agent confirms that any natural-language summary of a change matches what the code actually does, catching confidently worded but inaccurate claims.

### 8.5 How Output Was Corrected and Improved

Typical corrections applied during review:

- Tightening domain invariants the AI left lax (for example, enforcing title presence and a valid status in the entity rather than only at the API boundary).
- Removing duplication the AI introduced across repository methods by extracting a shared row-mapping helper (DRY).
- Replacing any over-engineered abstraction with the simplest construct that satisfies the requirement (KISS / YAGNI).
- Correcting error handling so the API returns the right status codes (404 for a missing or non-owned task, 400 for validation failures, 401 for missing authentication).

### 8.6 Edge Cases, Authentication, and Validation

- **Authentication.** JWT bearer tokens; protected endpoints reject requests without a valid token (401). Tokens are signed with a key supplied through configuration, never committed.
- **Authorisation / ownership.** Every task query is scoped by `user_id`; a user cannot access another user's task. Cross-user access returns 404 to avoid disclosing that a resource exists.
- **Validation.** Title required and length-bounded; status restricted to the known enum values; due date validated. Invalid input returns 400 with a structured error before reaching the data layer.
- **Edge cases.** Update or delete of a non-existent or non-owned task returns 404; duplicate registration returns a clear 409/400; all SQL is parameterised against injection; null handling for optional fields (description, due date) is explicit in both the SQL and the mapping.
