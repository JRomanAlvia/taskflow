# Design Reference (Shared Memory)

The approved UI design that the Frontend Engineer implements against. Produced in the UI design phase with Claude Design, then captured here. The Angular app is written by hand from this reference (layout, component breakdown, design tokens) — the design output is a reference, not production Angular.

> Status: to be filled in after the Claude Design phase. The Claude Design prompt is in `docs/ai-orchestration-and-genai.md`.

## UX principles (confirmed)

This is a simple SPA. Optimise for ease of use and understanding over visual flourish.

- **Fewest clicks possible** — common actions (create a task, change status, edit) reachable in as few steps as possible; prefer inline editing and a single-screen flow over multi-step navigation.
- **Reduced white space** — a compact, information-dense layout so the user sees their tasks without excessive scrolling, while keeping it readable.
- **No over-complexity** — only the screens and controls the use case needs (auth, dashboard, task form). No settings pages, dashboards-within-dashboards, or features no requirement calls for (YAGNI).
- **Easy to understand** — clear labels, obvious status indication, immediate feedback on actions. A first-time user should grasp the app without instructions.

## Screens (planned)

- **Auth screen** — login and registration, with inline validation and clear error feedback.
- **Tasks dashboard** — the signed-in user's tasks as a list or cards, each showing title, status (Pending / In Progress / Done with colour coding), and due date, plus create / edit / delete actions. Includes empty and loading states.
- **Task form** — create/edit dialog or page with fields for title, description, status, and due date, and inline validation.

## Design system (to capture from Claude Design output)

- **Colours** — primary, surface/background, text, and status colours for Pending / In Progress / Done.
- **Typography** — font family and the heading/body/caption scale.
- **Spacing** — base spacing unit and layout rhythm.
- **Core components** — button, input, select, card, dialog.

Fill each section with the concrete tokens and component specs once the design is approved, so the Frontend Engineer has exact values to implement.
