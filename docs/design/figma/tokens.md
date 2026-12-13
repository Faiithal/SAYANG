# Design tokens

Extracted from Figma variables/styles on the SAYANG screens. Everything is
Bootstrap 5 defaults **except** the `SAYANG/*` and `Green/*` entries, which are
the brand green.

## Colors

### Brand / theme

| Token | Value | Use |
|---|---|---|
| `colors/green/green-500` | `#198754` | Primary CTA green (Bootstrap `success`) |
| `Theme/Success` | `#198754` | Success buttons, price text, links |
| `Green/800` | `#0A3622` | Logo text, headings on light green, alert text |
| `Green/100` | `#D1E7DD` | Success alert background, soft green surfaces |
| `Theme/Danger` | `#DC3545` | Destructive / validation |
| `Theme Colors/Primary` | `#0D6EFD` | Bootstrap default (rarely used; brand is green) |
| `Theme Colors/Secondary` | `#6C757D` | Secondary text/buttons |

### Neutrals

| Token | Value | Use |
|---|---|---|
| `Gray/Black` / `HitBox` card caption | `#000000` | Caption/black accents |
| `Gray/800` | `#343A40` | Strong body text |
| `Body Text/Body Color` | `#212529` | Default body copy |
| `Gray/600` / `Theme Colors/Secondary` | `#6C757D` | Muted text, meta, store names |
| `Gray/400` | `#CED4DA` | Disabled borders |
| `Gray/300` / `Theme/Border` | `#DEE2E6` | Card borders, dividers, table lines |
| `Gray/100` / `Theme/Light` | `#F8F9FA` | Page background, zebra rows, footer bg |
| `Gray/White` / `Theme/Body Background` | `#FFFFFF` | Cards, nav, body |

### Component tokens

| Token | Value |
|---|---|
| `Components/Alert/Success/Background` | `#D1E7DD` |
| `Components/Alert/Success/Border` | `#A3CFBB` |
| `Components/Alert/Success/Text` | `#0A3622` |
| `Components/List group/.../Default Text` | `#212529` |
| `Components/List group/.../Default Background` | `#FFFFFF` |
| `Components/List group/.../Default Border` | `#DEE2E6` |
| `Components/Card/Border` | `#000000` (set to `#DEE2E6` in practice) |

> Card borders on the actual screens render as `#DEE2E6` with radius `0.5rem`.
> The `#000000` card tokens are library defaults that the screens override.

## Typography

Font: **Roboto** (loaded as `Roboto`; the Foundations page also mentions Inter/Muli
for the kit itself — the SAYANG screens use Roboto).

| Style | Size | Weight | Line height | Tracking | Use |
|---|---|---|---|---|---|
| `Heading/H1` | 40 | 400 | 1.2 | 0 | Page title (e.g. "Love good food.") |
| `Heading/H2` | 32 | 400 | 1.2 | 0 | Section headings |
| `Heading/H3` | 28 | 400 | 1.2 | 0 | Card/heading large |
| `Heading/H5` | 20 | 400 | 1.2 | 0 | Sub-headings |
| `Heading/H6` | 16 | 400 | 1.2 | 0 | Small headings |
| `Body/Lead` | 20 | 400 | 1.5 | 0 | Intro paragraph under H1 |
| `Body/Regular` | 16 | 400 | 1.5 | 0 | Default body |
| `Body/Small` | 14 | 400 | 1.5 | 0 | Meta, captions, helper text |
| `Body/Bold` | 16 | 400* | 1.5 | 0 | Emphasis (style is Regular in Figma — use `<strong>`) |
| `SAYANG/Body/Bold strong` | 16 | 700 | 1.5 | 0 | Prices, key values |

\* The `Body/Bold` style resolves to weight 400 in Figma; the screens achieve bold
text with `SAYANG/Body/Bold strong` (700) or `<strong>`.

Common in-screen sizes not registered as styles: 48 px page hero ("Your next good
meal.", "Good food, not gone to waste.") and 24 px section lead. Treat 48 as
`h1` / display and 24 as `h4` sizing when implementing.

## Radii (Components → Radius)

| Token | Value |
|---|---|
| `radius-sm` | `0.25rem` (4 px) |
| default | `0.375rem` (6 px) |
| `radius-lg` | `0.5rem` (8 px) — buttons, cards, inputs |
| `radius-1` | `1rem` |
| `radius-2` | `2rem` |
| `radius-pill` | `50rem` |

## Layout metrics

| Metric | Value | Notes |
|---|---|---|
| Frame width | `1440` | Desktop artboard |
| Content column | `1200` | x = 120 → 1320 |
| Page side margin | `120` | 1200 + 2×120 |
| Navigation height | `88` | Sticky top bar, white, bottom border |
| Nav inner bar | `1043 / 1022 / 1034 / 961` | Varies with account name + CTA width; use flex space-between |
| Button height | `38` | Bootstrap `.btn` default (16 px / 1.5 + 2×6 px padding) |
| Input row (label + control) | `86` | ~24 px label + 8 px gap + 54 px control |
| Footer links block | `1200 × 152` | 4 columns |
| Legal bar | `1200 × 46` | Copyright row |
| Content top offset | `88` | Nav ends at y=88 on every authenticated/public screen |
| Checkout columns | main `744` + summary `424`, 32 px gutter | |

## CSS variable starter (Bootstrap override)

```css
:root {
  --bs-success: #198754;
  --bs-success-rgb: 25, 135, 84;
  --bs-body-color: #212529;
  --bs-body-bg: #ffffff;
  --bs-border-color: #dee2e6;
  --bs-secondary-color: #6c757d;
  --bs-tertiary-bg: #f8f9fa;
  --bs-border-radius: 0.375rem;
  --bs-border-radius-lg: 0.5rem;
  --bs-body-font-family: Roboto, system-ui, -apple-system, "Segoe UI", sans-serif;
}
```

Page background is `#F8F9FA` (`bg-body-tertiary`) with white cards; nav and footer
are white with `#DEE2E6` borders.
