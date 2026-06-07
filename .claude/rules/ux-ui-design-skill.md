# UX/UI Design Skill

> Check `knowledge/` for any project-specific design specification.
> When a project design spec exists, it takes precedence over the defaults below.
> This file provides the baseline design system skill layer that all frontend agents must follow.

## Design Principles

1. **Anti-Slop** — No generic AI aesthetics. Every design decision must be intentional.
2. **Dark-First** — Design for dark mode first; light mode is the secondary variant.
3. **Content Density** — Enterprise tools should show information, not waste space.
4. **System Thinking** — Components are part of a larger system. Consistency over uniqueness.
5. **Accessibility as Craft** — Not an afterthought. WCAG 2.1 AA minimum.

## Design Tokens (Recommended Defaults)

> Override these per-project via `knowledge/` design specifications.

### Typography

| Role | Font | Size | Weight | Line Height |
|------|------|------|--------|-------------|
| Page title | Inter | 24px | 700 | 1.3 |
| Section heading | Inter | 18px | 600 | 1.4 |
| Card heading | Inter | 15px | 600 | 1.5 |
| Body | Inter / Noto Sans SC | 15px | 400 | 1.6–1.75 |
| Caption/meta | Inter | 13px | 400 | 1.5 |
| Code/IDs | JetBrains Mono | 13px | 400 | 1.6 |

### Color Tokens (CSS Variables)

```css
:root {
  /* Light */
  --color-bg-page: #fafafa;
  --color-bg-card: #ffffff;
  --color-bg-elevated: #f1f5f9;
  --color-text-primary: #0f172a;
  --color-text-muted: #64748b;
  --color-accent: #2563eb;
  --color-accent-success: #059669;
  --color-accent-warning: #d97706;
  --color-accent-destructive: #dc2626;
  --color-border: #e2e8f0;
}

.dark {
  --color-bg-page: #0c0c0c;
  --color-bg-card: #141414;
  --color-bg-elevated: #1a1a1a;
  --color-text-primary: #e2e8f0;
  --color-text-muted: #94a3b8;
  --color-accent: #3b82f6;
  --color-accent-success: #10b981;
  --color-accent-warning: #f59e0b;
  --color-accent-destructive: #ef4444;
  --color-border: #27272a;
}
```

### Spacing Scale

Base unit: 4px. Scale: 4, 8, 12, 16, 20, 24, 32, 40, 48, 64.

### Border Radius

- Small (tags, badges): 4px
- Medium (buttons, inputs): 8px
- Large (cards, modals): 12px
- Full (avatars): 9999px

### Shadows

```css
--shadow-sm: 0 1px 2px 0 rgb(0 0 0 / 0.05);
--shadow-md: 0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1);
--shadow-lg: 0 10px 15px -3px rgb(0 0 0 / 0.1), 0 4px 6px -4px rgb(0 0 0 / 0.1);
```

## Motion Tiers

| Tier | Duration | Easing | Use Case |
|------|----------|--------|----------|
| Instant | 0ms | none | Theme toggle, checkbox |
| Micro | 100–150ms | ease-out | Hover states, focus rings, tooltip show |
| Standard | 200–250ms | ease-in-out | Page transitions, sidebar collapse, tab switch |
| Expressive | 300–500ms | cubic-bezier(0.34, 1.56, 0.64, 1) | Modal enter, status bounce, toast slide |

**Always respect `prefers-reduced-motion`** — degrade to instant state changes.

## Component Patterns

### Cards

- Background: `--color-bg-card`
- Border: 1px solid `--color-border`
- Border radius: 12px
- Padding: 20–24px
- No heavy shadows in dark mode (use border contrast instead)

### Buttons

- Primary: accent bg, white text, medium radius
- Ghost: transparent bg, text color, border on hover
- Destructive: red bg, white text
- Height: 36px (default), 32px (compact), 40px (large)
- Icon buttons: 36px square, icon-only with tooltip

### Status Badges

- Rounded pill shape (9999px)
- 12px font, 400 weight
- 4px padding horizontal, 2px vertical
- Color transition 300ms on state change

### Data Tables

- 13px body text, 600 weight headers
- Alternating row backgrounds in light mode (subtle)
- Hover row highlight
- Sticky header on scroll
- Sortable columns with arrow indicators

## Pencil Design Tool

`agent-ux-ui-designer` uses the **Pencil MCP** server to maintain two living design files in `knowledge/design/`. These are the canonical visual artefacts for the project.

> `.pen` files are encrypted. Never use `Read`, `Write`, `cat`, or text-based tools on them. Use only `pencil` MCP tools.

### File 1 — Design System (`knowledge/design/design-system.pen`)

Contains five required frames:

| Frame | Contents |
|-------|----------|
| `00-tokens` | All color, spacing, radius, and shadow tokens — light and dark |
| `01-typography` | Type specimen for every role in the type scale |
| `02-colors` | Color swatches grid comparing light vs. dark semantic tokens |
| `03-components` | Base component library (Button, Badge, Input, Card, Modal, Table, Toast, Sidebar nav) with all states |
| `04-motion` | Motion tier reference (Micro / Meso / Macro) with duration and easing annotations |

**Created:** once, at project/sprint start.
**Updated:** when tokens change, or new components enter the system.

### File 2 — Webapp UX (`knowledge/design/webapp-ux.pen`)

One frame per application route or major modal. Frame naming: `<route>-<state>` (e.g. `dashboard-default`, `studio-pipeline-edit`, `auth-login-error`).

Each frame must show:
- Desktop layout at 1440px canvas width
- Responsive annotations for 768px and 375px breakpoints
- All states: default, loading (skeleton), empty, error
- Annotation layer: component names, token references, interaction notes

**Created:** before implementation of the first UI task.
**Updated:** at the spec phase of any task that adds or changes a page; again in Compact phase after the PR merges.

### Pencil workflow (standard sequence)

```
1. mcp__pencil__open_document        ← open target .pen file (or batch_design to create)
2. mcp__pencil__get_editor_state     ← read existing frames and layers
3. mcp__pencil__get_guidelines       ← load design grid / constraints
4. mcp__pencil__find_empty_space_on_canvas ← safe placement for new frames
5. mcp__pencil__batch_design         ← create or update frames
6. mcp__pencil__get_screenshot       ← visual verification
7. mcp__pencil__snapshot_layout      ← persist layout state
```

Additional tools as needed:
- `mcp__pencil__get_variables` / `mcp__pencil__set_variables` — read/write design token variables
- `mcp__pencil__search_all_unique_properties` — audit token consistency across the file
- `mcp__pencil__replace_all_matching_properties` — apply a global token rename or value change
- `mcp__pencil__export_nodes` — export frames for docs or developer handoff
- `mcp__pencil__batch_get` — read properties of specific nodes

---

## Quality Checklist

Before any UI component ships, verify:

- [ ] Matches design tokens (colors, typography, spacing, radius)
- [ ] Works in both light and dark mode
- [ ] Responsive: desktop (>=1280px), tablet (768-1279px), mobile (<768px)
- [ ] Keyboard navigable with visible focus indicators
- [ ] Animations respect `prefers-reduced-motion`
- [ ] Color contrast >= 4.5:1 for text
- [ ] Loading state (skeleton) defined
- [ ] Empty state designed
- [ ] Error state handled
- [ ] No layout shift on data load (skeleton dimensions match content)
