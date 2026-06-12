# Open Questions (Shared Memory)

Items needing a decision. The Product Owner triages these and escalates only the critical ones to the human. Resolve the rest within the team.

| # | Question | Raised by | Status | Resolution |
|---|---|---|---|---|
| 1 | Seeded demo data: how many users and tasks, and what demo credentials? | Product Owner | resolved | 9 users, 50 tasks total, distributed across users with a mix of statuses and due dates. See `decisions.md` → Seeded demo data. |
| 2 | UI direction for the Angular build. | Product Owner | resolved | User-friendly and simple: fewest clicks possible, reduced white space, no over-complexity. It is a simple SPA — optimise for ease of use and understanding. See `design.md` → UX principles. Final palette/typography/components still to capture from the Claude Design output. |

| 3 | Windows App Control (Smart App Control/WDAC) intermittently blocks `Assembly.Load` of freshly built, unsigned project DLLs in the architecture tests (FileLoadException 0x800711C7). Verified environmental: reproduces at clean HEAD; verdict is per-file-hash and flips between rebuilds (hit Infrastructure.Tests, later Application.Tests, while identical patterns pass elsewhere in the same run). | backend-engineer / verification-agent | resolved | Architecture tests now read the AssemblyRef metadata table via in-box `System.Reflection.Metadata` (PEReader over a plain file stream — no runtime load, no new package; simpler than MetadataLoadContext, which would need a NuGet package and a resolver). Block reproduced at baseline, then two delete-bin/rebuild/rerun cycles passed all four test projects. No App Control allow rule needed. |

Add new questions as they arise. When resolved, record the decision here and, if it is a confirmed design decision, also update `decisions.md` or `contracts.md`.
