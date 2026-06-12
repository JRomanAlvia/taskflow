# CLAUDE.md — TaskFlow

Project-level instructions for Claude Code. This file is loaded automatically and applies to all work in this repository.

## What this project is

TaskFlow is a task management application built for a technical assessment. Authenticated users perform CRUD on their own tasks (title, description, status, due date). It is intentionally small; the emphasis is on architecture, testing, and a disciplined way of working.

## How we work

This project is built by a small team of specialist agents coordinated by a Product Owner, defined in `.claude/agents/`:

- **product-owner** — orchestrates: owns the user story, decomposes and assigns work, integrates results, curates shared memory, and is the bridge to the human.
- **backend-engineer** — implements the .NET backend test-first under Clean Architecture.
- **frontend-engineer** — implements the Angular frontend against the design reference and API contract.
- **code-quality-reviewer** — gates commits on code quality; returns specific, actionable findings.
- **verification-agent** — gates commits on correctness and guards against hallucinated APIs/packages.

Shared memory lives in `.agents/context/` and is the team's source of truth: `decisions.md`, `contracts.md`, `conventions.md`, `design.md`, `state.md`, `open-questions.md`. Read the relevant files before acting; record outcomes and new questions after.

## Hard constraints

- .NET 10 (LTS), ASP.NET Core Web API, PostgreSQL via the **raw Npgsql** driver.
- **No Entity Framework, no Dapper, no Mediator.** Use plain injectable application services.
- Clean Architecture: Domain, Application, Infrastructure, Web. The Application layer must not reference Infrastructure or the web framework; it defines interfaces that Infrastructure implements.
- Test-driven development across all layers (xUnit, NSubstitute, FluentAssertions; Testcontainers for repository tests).
- Auth via JWT; password hashing via BCrypt. No ASP.NET Core Identity EF stores.
- Frontend: Angular 21 (standalone components, signals).

## Quality gates and commits

Every change is reviewed independently by the code-quality-reviewer and the verification-agent. A change is committed only after both pass and the Product Owner accepts it. Commit only functional, reviewed units — never empty scaffolding on its own. Use Conventional Commits.

## Principles

DRY, KISS, YAGNI, SOLID. Prefer the simplest design that meets the requirement. No speculative abstraction. Never commit secrets; the JWT key and connection string come from configuration.
