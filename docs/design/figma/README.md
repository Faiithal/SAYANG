# SAYANG — Figma design reference

Snapshot of the SAYANG website design taken from Figma so it can be used without
re-opening the file. Everything here is read-only reference material.

| | |
|---|---|
| File | **SAYANG Website** |
| File key | `FGL01qE1phT9len2DLD9ra` |
| URL | https://www.figma.com/design/FGL01qE1phT9len2DLD9ra/SAYANG-Website |
| Design page | `Website` (`5495:2`) → `Section 1` (`5626:7415`) |
| Canvas | 1440 px frames, 1200 px content column (120 px side margins) |
| Base kit | Bootstrap 5 UI Kit (design tokens are Bootstrap defaults + SAYANG green) |
| Captured | 2026-12-12 |

> The repo already vendors **Bootstrap 5.3.8** at
> `SAYANG.Web/wwwroot/lib/bootstrap`, and most Figma layers are named after their
> Bootstrap component (`Bootstrap success button`, `Bootstrap form`, `navbar-nav`, …),
> so designs map 1:1 to markup/classes.

## Contents

| Path | What it is |
|---|---|
| `screens.md` | Every screen: frame ID, size, access role, section structure |
| `tokens.md` | Colors, typography scale, radii, layout metrics |
| `tokens.json` | Same tokens in machine-readable form |
| `components.md` | Component & reusable-instance inventory from the design system pages |
| `screens/*.png` | Full-resolution render of every screen (1440 px wide) |

Cross-reference: `docs/PRD.md` §7 *Screen Inventory* lists the same frame IDs and
user roles; this folder adds the visual/structural detail.

## Document structure in Figma

| Page | Node | Purpose |
|---|---|---|
| 📦 Thumbnail | `139:170` | File cover (Bootstrap UI Kit template art) |
| 🎨 Foundations | `3888:1152` | Colors, typography, fonts, spacing, shadows |
| ⚛️ Components | `3787:1014` | Buttons, badges, inputs, alerts, navs, pagination, radius |
| 🚀 Bootstrap UI Kit | `0:1` | Imported Bootstrap 5 component library |
| ⛳ Icons | `1314:464` | Icon set |
| 📗 Changelog | `1101:350` | Kit changelog |
| **Website** | `5495:2` | **All 17 SAYANG screens** (the real deliverable) |
| Basic MVP Design (Test Controller Actions) | `5587:3944` | Scratch/experiment page |

## Refreshing this snapshot

Figma MCP tools require a `create_session` call first, then the returned
`sessionId` must be passed to every file call.

```
create_session  { fileKey: "FGL01qE1phT9len2DLD9ra", description: "..." }
get_metadata    { sessionId, fileKey, nodeId: "5495:2" }        // page outline (XML)
get_design_context { sessionId, fileKey, nodeId: "<frame id>",
                     skillNames: "resource:figma-design-to-code" } // code + screenshot
get_screenshot  { sessionId, fileKey, nodeId: "<frame id>", maxDimension: 2000 }
get_variable_defs { sessionId, fileKey, nodeId: "<frame id>" }  // design tokens
get_libraries   { sessionId, fileKey }
```

Notes learned the hard way:

- Access is per Figma account. The MCP session is authenticated as
  `renzgabrielevangelista29@gmail.com`; the file must be **shared with that email**
  or moved into a project in *Renz Gabriel Evangelista's team*. "Anyone with the
  link" does **not** grant API access.
- `get_variable_defs` and some tools report *"nothing selected"* when the node is
  not resolvable in the desktop app; retry with an explicit `nodeId` inside a
  frame.
- Asset URLs returned by `get_design_context` / `get_screenshot` are short-lived.
  Download anything you need immediately (that is how `screens/*.png` was made).
- `get_context_for_code_connect` returns component properties/variants when a
  component set needs to be mapped to code.

## Using this with the app

1. Pick the screen in `screens.md` and open its PNG as the visual target.
2. Read the section list to know the page skeleton (`navbar` → `header` →
   `section(s)` → `footer`).
3. Build with Bootstrap 5.3 classes already available in the repo, using
   `tokens.md` for the exact greens/greys and the Roboto type scale.
4. Keep `docs/PRD.md` and `docs/ERD.md` as the source of truth for behavior and
   data — this folder only covers presentation.
