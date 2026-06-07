# TASK0009 — webapp - Demo UI/UX misalignment with approved design

**Type:** bug
**Priority:** P1
**Estimated Effort:** M
**Status:** done
**Assigned Roles:** agent-ux-ui-designer, agent-software-engineer, agent-qa
**Reported by:** user
**Reported date:** 2026-06-06
**Closed date:** 2026-06-06

## Description

The running demo at `localhost:3000/demo` does not match the approved Pencil design spec at `knowledge/design/webapp-ux.pen`. Visual tokens (colours, spacing, typography, border radii, shadow), component layout, and panel proportions diverge from the canonical design. This was not caught because the TASK0007 design gate reviewed implementation completeness, not pixel-level fidelity against the Pencil file.

## Steps to Reproduce

1. Open `knowledge/design/webapp-ux.pen` via Pencil MCP (`mcp__pencil__open_document`, `mcp__pencil__get_screenshot`).
2. Navigate to `localhost:3000/demo` in the browser.
3. Compare each frame (sidebar, conversation thread, activity cards, input bar, info panel) side-by-side.

## Expected Behaviour

Every rendered component matches the Pencil `webapp-ux.pen` frames for:
- Colour tokens (backgrounds, borders, text, accents) aligned to `design-system.pen` `00-tokens` frame.
- Typography scale (size, weight, line-height) per `01-typography` frame.
- Spacing (padding, gap, margin) on 4 px base scale.
- Border radii: 4 px tags, 8 px buttons/inputs, 12 px cards/panels.
- Shadows: dark-mode uses border contrast, not heavy box-shadow.
- Panel layout: sidebar 240 px, activity feed ~300 px, conversation thread fills remainder.

## Actual Behaviour

The rendered UI uses ad-hoc Tailwind classes inconsistent with the design system tokens. Specific misalignments observed in the screenshot:
- Activity cards use inconsistent padding and border styles.
- Info panel (right side) header and provider/tool sections have incorrect spacing.
- Colour contrast for muted text (`--color-text-muted`) appears lighter than specified.
- Badge/chip components do not match the status badge spec (pill shape, 12 px font).

## Root Cause Analysis

`webapp/` components were implemented during TASK0007 without a final design-gate pass comparing each rendered route against `webapp-ux.pen`. The Pencil design file was created but the SE did not run `mcp__pencil__get_screenshot` to validate each frame before shipping. The design tokens in `ux-ui-design-skill.md` were used as guidelines but the Pencil file is the canonical source and was not read at implementation time.

**Affected files:**
- `webapp/app/demo/page.tsx` — panel layout proportions
- `webapp/components/StepCard.tsx` — activity card spacing/borders
- `webapp/components/InfoPanel.tsx` — right panel layout
- `webapp/components/ConversationView.tsx` — message thread styling
- `webapp/components/QueryInput.tsx` — input bar tokens
- `webapp/components/SessionSidebar.tsx` — sidebar layout
- `webapp/app/globals.css` — CSS variable token definitions

## Acceptance Criteria

- [ ] AC1: Given the Pencil `webapp-ux.pen` frames are open, When each frame is compared to the rendered `/demo` route, Then all colour tokens, spacing values, typography sizes, border radii, and shadow styles match the spec within ±2 px / ±2% tolerance.
- [ ] AC2 (regression): Given the existing SSE streaming and session features are in place, When the UI tokens are updated, Then all streaming and session functionality continues to work without regression (all existing E2E flows pass).
- [ ] AC3 (dark mode): Given the app renders in dark mode (class `dark` on `<html>`), When viewed at 1440 px, 768 px, and 375 px, Then no element has colour contrast below WCAG 2.1 AA (4.5:1 for text) and no layout overflow occurs.
- [ ] AC4 (design gate): Given the updated components, When `agent-ux-ui-designer` runs the quality checklist in `rules/ux-ui-design-skill.md`, Then all checklist items pass.

## Affected Files

- `webapp/components/StepCard.tsx` — activity card tokens
- `webapp/components/InfoPanel.tsx` — panel spacing
- `webapp/components/ConversationView.tsx` — message thread
- `webapp/components/QueryInput.tsx` — input bar
- `webapp/components/SessionSidebar.tsx` — sidebar
- `webapp/app/demo/page.tsx` — panel proportions
- `webapp/app/globals.css` — CSS token variables

## Dependencies

None — purely frontend; no backend or migration changes required.

## Technical Notes

- Use `mcp__pencil__open_document` + `mcp__pencil__get_screenshot` to read the canonical frames before editing any component.
- Use `mcp__pencil__get_variables` to extract the exact token values from `design-system.pen`.
- CSS variables must be defined in `globals.css` and referenced in Tailwind via `tailwind.config.js` custom colours — no ad-hoc hex values in component files.
- Design gate is mandatory per `rules/process.md` Phase 5 — `agent-ux-ui-designer` must sign off before PR merge.
- Reference: `rules/ux-ui-design-skill.md` quality checklist.
