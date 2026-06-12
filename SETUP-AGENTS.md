# Setup: placing the working files

These files are delivered under plain folder names so they were easy to generate and review. When you set up the Git repository, move them into the dot-prefixed locations that Claude Code and the shared-memory convention expect.

## Move the folders

| Delivered here | Move to (in your repo) |
|---|---|
| `agents/` | `.claude/agents/` |
| `context/` | `.agents/context/` |
| `CLAUDE.md` | repo root (`CLAUDE.md`) — keep as is |

Copy the two shareable planning docs into the repo's `docs/`, dropping the number prefixes so the in-repo references resolve:

| Planning doc | Copy to |
|---|---|
| `docs/01-architecture-and-decisions.md` | `docs/architecture-and-decisions.md` |
| `docs/02-ai-orchestration-and-genai.md` | `docs/ai-orchestration-and-genai.md` |

After moving:

```
taskflow/
├─ .claude/agents/        (was agents/)
│   ├─ product-owner.md
│   ├─ backend-engineer.md
│   ├─ frontend-engineer.md
│   ├─ code-quality-reviewer.md
│   └─ verification-agent.md
├─ .agents/context/       (was context/)
│   ├─ decisions.md  contracts.md  conventions.md
│   ├─ design.md     state.md      open-questions.md
├─ CLAUDE.md
├─ docs/                  (copy in 01 and 02 from the planning docs)
└─ ... (src/, tests/, frontend/, docker-compose.yml, README.md once the build starts)
```

## Notes

- The agent files reference shared memory by its target path (`.agents/context/...`). Once you move `context/` to `.agents/context/`, those references resolve correctly.
- `CLAUDE.md` is loaded automatically by Claude Code from the repo root.
- Keep your presentation outline (`04-presentation-outline.md`) **out** of the repo — it is private prep, not a submission artifact.
