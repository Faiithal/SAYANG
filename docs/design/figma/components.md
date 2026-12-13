# Components

The file is built on the **Bootstrap 5 UI Kit** (`0:1`) and layers SAYANG-specific
compositions on top. Most layers are named after the Bootstrap component they use,
so implementation is a direct class mapping.

## Design-system pages

| Page | Node | Contains |
|---|---|---|
| ⚛️ Components | `3787:1014` | Buttons, Badges, Form Inputs, Alert, Button group, Lists Group, Navs, Pagination, Radius |
| 🎨 Foundations | `3888:1152` | Color palette, Typography, Fonts, Spacing, Shadows, Header/PageTitle/Logo symbols |
| ⛳ Icons | `1314:464` | Icon set (`shield-check`, `check-circle`, `bag-heart`, `hamburger-menu`, …) |

## Library components (Components page)

| Group | Node | Variants present |
|---|---|---|
| Buttons | `3787:1016` | Solid success/primary/secondary, outline, sizes; `stack` = all variants in `3787:1020` |
| Button group | `3910:1815` | `ButtonLeft` `3910:1241`, `ButtonMiddle` `3910:1242`, `ButtonRight` `3910:1243` |
| Badges | `3800:967` | Default + `Frame 1` `3888:1128` |
| Form Inputs | `3819:1218` | Text `input` `3814:1096` / `3817:2199`, `textarea`, `radios` `3819:1131`, `radioIcons` `3819:1249`, `checkboxIcons` `3888:1039`, `checks` `3888:1062` |
| Alert | `3901:1062` | Success alert (`3901:1122`) with icon + content |
| Lists Group | `4005:1760` | `ListGroupItems` `4005:1735` |
| Navs | `4089:1552` | `NavItems` `4091:1602`, `navbar-nav` `4202:1900`, `hamburger-menu` `4202:1936` |
| Pagination | `4195:1863` | `Pagination` `4194:1593` |
| Radius | `4434:893` | 0.25 / 0.375 / 0.5 / 1 / 2 / 50 rem swatches |
| Shadows | `3890:2186` | Three elevation swatches |
| Header / PageTitle / Logo | `1102:35`, `1456:160`, `1102:32` | Documentation-page symbols (not SAYANG UI) |

Bootstrap 5.3.8 is vendored in the app, so all of these exist as `.btn`,
`.btn-group`, `.badge`, `.form-control`, `.form-check`, `.alert`, `.list-group`,
`.nav`, `.navbar-nav`, `.pagination`, `.rounded-*`, `.shadow-*`.

## SAYANG composition layer (used by the real screens)

### Shell

| Component | Nodes (example) | Notes |
|---|---|---|
| `Navigation · guest` | `5626:7621`, `5626:7432`, `5626:7581` | White bar, 88 px, logo left; links *Our mission*, *Help centre*; Log in (outline) + Sign up (solid) right |
| `Navigation · buyer` | `5626:7683`, `5626:7857`, `5626:8095` | Logo, buyer links (*Browse food*, *My reservations*, *Dashboard*), account name text, Logout |
| `Navigation · store` | `5626:7905`, `5626:8145`, `5626:8204` | Logo, store links (*Dashboard*, *Food listings*, *Reservations*), account name, Logout. Bar is narrower (961 px inner) because the name is long |
| `Bootstrap desktop navigation` | `5626:7622`, `381:250164` brand | Instance of the library navbar; brand = 30×24 bag-heart SVG + 28 px "SAYANG" in Green/800 |
| `Footer links` | `5626:7660`, `5626:7725`, `5626:7822`, … | 1200×152, 4 columns: brand blurb, Explore, Get to know us, Contact details |
| `Legal and copyright` | `5626:7680`, `5626:7745`, … | 1200×46 separated by a top border |

### Content

| Component | Nodes | Description |
|---|---|---|
| Food card | inside `5626:7637`, `5626:8106` | White card: name, store (grey), `₱ discounted` + struck `₱ original`, "50% off · N meals available", outline *Register to view* / *View* button, footer strip with daily pickup window. ~289 px wide in a 4-up grid |
| Store group (browse) | `5626:7702` | Store header + row of listing cards, grouped by store |
| Step column | `5626:7645`, `5626:7535` | `01/02/03` numeral, title, description |
| Mission pillar | `5626:7523` | Three equal columns |
| Auth form | `5626:7423`, `5626:7439`, `5626:8268` | 480 px column: label (24 px), input (54 px), 8 px gap; 86 px per field row |
| Role card | `5626:8067` | Two large selectable buyer/store cards |
| Stat card ("Today at a glance") | `5626:7917`, `5626:8157`, `5626:8216` | Four cards, 1200×130 |
| Listing table | `5626:7925` + `5626:7932`, `5626:8165` + `5626:8172` | Header row + 41 px rows; edit/availability actions |
| Reservation card | `5626:7873` (expanded 313 px), `5626:7876` (collapsed 239 px) | Pickup code, listing summary, status, quantity, total, actions |
| Store reservation card | `5626:7943`, `5626:8223` | Buyer name, code, quantity, amount to collect, pickup window, "Mark picked up" |
| Status filters | `5626:7866` | Button group: All / Pending / Picked up / Cancelled |
| Order summary | `5626:7469` | 424 px sticky-ish panel: line items, totals, confirm button |
| Pickup-code block | `5626:7806` | 1200×162 highlighted panel, code `SYG-MMDD-NNN` |
| Checklist | `5626:7819` | Two/three inline checks with icons |
| Pickup & safety notice | `5626:7773`, `5626:7548` | Success alert, 1200×56 |
| FAQ accordion | `5626:7596` | Bootstrap accordion, 1200×424 |
| Breadcrumb | `5626:7862`, `5626:8150`, `5626:7753` | `Home / Section / Page`, 14 px grey |
| Icon badge | `5626:7452` (`shield-check`), `5626:7803` (`check-circle`) | 48–80 px line icons in success green |

## Implementation notes

- Buttons are 38 px tall (Bootstrap `.btn` default) — do **not** use `.btn-lg`
  unless a design shows one; checkout primary actions are full-width.
- Cards use `border: 1px solid var(--bs-border-color)` and `border-radius: .5rem`;
  no drop shadows on content cards (shadows exist only in the kit).
- Tables are borderless except row separators (`#DEE2E6`); header labels are
  14 px uppercase-ish grey.
- The logo is an SVG (`bag-heart`); it is exported as an asset from Figma rather
  than redrawn. See `screens/home.png` for the lockup (icon + 28 px wordmark).
- The nav collapses to a hamburger below the Bootstrap `sm` breakpoint; the
  Figma file only specifies desktop (1440 px).

## Code Connect

No Code Connect mappings exist yet. When mapping SAYANG components to Razor
partials, use `get_context_for_code_connect` on a component to pull its property
definitions/variants, then `add_code_connect_map` / `send_code_connect_mappings`.
