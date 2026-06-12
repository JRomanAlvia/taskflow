# Design Reference (Shared Memory)

The approved UI design that the Frontend Engineer implements against. Produced in the UI design phase with Claude Design, then captured here. The Angular app is written by hand from this reference (layout, component breakdown, design tokens) — the design output is a reference, not production Angular.

> Status: design produced in Claude Design. The rendered prototype and design system are in `design/TaskFlow.html` and `design/TaskFlow Design System.html` (open in a browser to view). The core tokens are captured below. Confirm the status-colour mapping and the per-component spacing against the rendered page before/while implementing.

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

## Design system (captured from the Claude Design output)

### Colours

- **Primary** `#3a6ff7`; hover/active `#2f60e0`; subtle/tint background `#e9f0ff`.
- **Canvas / page background** `#eef2f7`.
- **Surfaces** white `#ffffff`; soft surface `#f5f8fc`.
- **Borders / dividers** `#e5eaf1`.
- **Text** primary `#101a2b` (deepest `#0c1320`); secondary `#5a6b82` / `#62738b`; muted `#97a4b8`.
- **Status colours** (confirm the mapping against the rendered page):
  - Pending — amber `#e0a32a`
  - In Progress — blue `#3a6ff7`
  - Done — green `#1fa363`
- **Danger / error** text `#bf2b30`; backgrounds `#fdecec` / `#fbdada`.
- **Dark panels** (e.g. nav/sidebar if used) `#243047`, `#1a2538`, `#101a2b`.

### Typography

- **Font family** `Geist`, with `-apple-system, BlinkMacSystemFont, sans-serif` fallback. Geist must be loaded (Google Fonts or self-hosted) in the Angular app.
- **Weights** 400 (regular), 500 (medium), 600 (semibold), 700 (bold).
- **Size scale (px)** 11–12 caption/labels · 13–14 body · 16 emphasised body · 19–22 subheadings · 28 headings · 34 display.

### Shape & spacing

- **Border radius** controls (button, input, select) ~8–9px; cards/panels ~12–16px; small chips/pills ~6–7px.
- **Density** compact per the UX principles — tight, readable spacing rather than generous white space.

### Core components

Button, input, select, card, dialog — styled with the tokens above. Use the rendered `design/` pages as the visual reference for exact padding, states (hover/focus/disabled), and the task-row/card layout.
