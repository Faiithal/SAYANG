# Screens

All frames live on the `Website` page (`5495:2`) inside `Section 1` (`5626:7415`),
at 1440 px wide. Renders are in [`screens/`](screens/). Access roles and database
behavior are defined in [`docs/PRD.md`](../../PRD.md) §7.

## At a glance

| Screen | Frame | Size | Access | Reusable parts |
|---|---|---|---|---|
| [Home](#home-page) | `5626:7620` | 1440×1620 | Guest | guest nav, food cards, steps, footer |
| [Choose account role](#choose-account-role) | `5626:8059` | 1440×1024 | Guest | guest nav, role cards, footer |
| [Buyer sign up](#buyer-sign-up) | `5626:7431` | 1440×1024 | Guest | guest nav, auth form, footer |
| [Store registration](#store-registration) | `5626:8258` | 1440×1024 | Guest | guest nav, auth form, footer |
| [Log in](#log-in) | `5626:7416` | 1440×1024 | Guest | guest nav, auth form, footer |
| [Our mission](#our-mission) | `5626:7501` | 1440×1941 | Public | guest nav, pillars, steps, footer |
| [Help centre](#help-centre) | `5626:7580` | 1440×1291 | Public | guest nav, FAQ accordion, footer |
| [Buyer dashboard](#buyer-dashboard) | `5626:8094` | 1440×1920 | Buyer | buyer nav, food cards, reservation cards |
| [Browse food](#browse-food) | `5626:7682` | 1440×1746 | Buyer | buyer nav, grouped listing cards |
| [Food details](#food-details) | `5626:7747` | 1440×1494 | Buyer | buyer nav, reserve panel, safety notice |
| [Reservation checkout](#reservation-checkout) | `5626:7443` | 1440×1290 | Buyer | buyer nav, contact form, order summary |
| [Reservation confirmation](#reservation-confirmation) | `5626:7797` | 1440×1655 | Buyer | buyer nav, pickup code, checklist |
| [My reservations](#my-reservations) | `5626:7856` | 1440×1727 | Buyer | buyer nav, status filters, reservation cards |
| [Store dashboard](#store-dashboard) | `5626:7904` | 1440×1642 | Store | store nav, stat cards, listing table, reservations |
| [Store food listings](#store-food-listings) | `5626:8144` | 1440×1213 | Store | store nav, stat cards, listing table |
| [Add / edit food listing](#add-edit-food-listing) | `5626:7978` | 1440×1589 | Store | store nav, editor form, live preview |
| [Store reservations](#store-reservations) | `5626:8203` | 1440×1357 | Store | store nav, stat cards, customer reservations |

Shared shell on every screen: **Navigation** (88 px) → **Page content** →
**Footer links** (1200×152) → **Legal and copyright** (1200×46).

---

## Guest / public screens

### Home page

`5626:7620` · 1440×1620 · `screens/home.png`

| Section | Node | Size | Contents |
|---|---|---|---|
| Navigation · guest | `5626:7621` | 1440×88 | Bootstrap navbar, logo `SAYANG bag-heart`, links *Our mission* / *Help centre*, Log in + Sign up |
| Welcome and food | `5626:7626` | 1200×356 | H1 "Love good food. / Hate food waste.", lead paragraph, *Register to browse* button, "Pickup only · Pay at the store", hero image slot (empty rectangle) |
| Good food, ready to rescue | `5626:7635` | 1200×38 | Section heading |
| — intro | `5626:7636` | 1200×24 | "Today's half-price finds in Manila…" |
| Featured food | `5626:7637` | 1200×241 | 4 food cards: Sizzling sisig ₱120/₱240, Pastry box ₱90/₱180, Roast chicken ₱150/₱300, Margherita ₱180/₱360 |
| Browse all food | `5626:7642` | 159×38 | Outline button |
| A little rescue. Three simple steps. | `5626:7644` | 1200×38 | Section heading |
| Three steps | `5626:7645` | 1200×114 | 01 Find, 02 Confirm, 03 Pick up and pay |
| Surplus disclaimer | `5626:7658` | 1200×21 | "Surplus is not expired food…" |
| Footer links | `5626:7660` | 1200×152 | Explore, Get to know us, Contact details |
| Legal and copyright | `5626:7680` | 1200×46 | "© 2026 SAYANG. All rights reserved." |

### Choose account role

`5626:8059` · 1440×1024 · `screens/choose-role.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · guest | `5626:8061` | Standard guest nav |
| Join SAYANG | `5626:8065` | 48 px heading |
| Intro | `5626:8066` | "Choose how you'll use SAYANG…" |
| Choose buyer or store | `5626:8067` | Two selectable role cards |
| Log in link | `5626:8070` | "Already have an account? Log in" |
| Footer + legal | `5626:8072`, `5626:8092` | |

### Buyer sign up

`5626:7431` · 1440×1024 · `screens/signup.png`

Centered 480 px auth column (`x=480`) inside the 1440 frame.

| Section | Node | Contents |
|---|---|---|
| Navigation · guest | `5626:7432` | |
| Sign up heading | `5626:7437` | Bootstrap title |
| Name · required | `5626:7438` | Label + input (86 px row) |
| Sign up form | `5626:7439` | Email, password, confirm password |
| Create account | `5626:7440` | Full-width success button (480×38) |
| Already have an account? | `5626:7441` | Log in link |
| SAYANG meaning | `5626:7442` | Small helper text |

### Store registration

`5626:8258` · 1440×1024 · `screens/store-registration.png`

Same 480 px auth shell as Buyer sign up, with:

| Section | Node |
|---|---|
| Store name · required | `5626:8265` |
| Store address · required | `5626:8266` |
| Account form | `5626:8268` |
| Create account button | `5626:8269` |

### Log in

`5626:7416` · 1440×1024 · `screens/login.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · guest | `5626:7417` | |
| Log in heading | `5626:7422` | |
| Log in form | `5626:7423` | Email + password (172 px) |
| Forgot password? | `5626:7424` | Right-aligned link |
| Remember me | `5626:7425` | Checkbox row |
| Log in as Buyer | `5626:7427` | Success button |
| Log in as Store | `5626:7428` | Secondary/outline button |
| New to SAYANG? | `5626:7429` | Sign up link |

> The two "Log in as …" buttons are role shortcuts used for demoing; in production
> they become a single login with role detection.

### Our mission

`5626:7501` · 1440×1941 · `screens/our-mission.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · guest | `5626:7502` | |
| Page introduction | `5626:7507` | 1200×223 hero |
| Why we rescue food | `5626:7515` | 1200×204 |
| Three things worth saving | `5626:7522` | Heading |
| Mission pillars | `5626:7523` | 1200×202, 3 columns |
| One rescue. Three simple steps. | `5626:7534` | Heading |
| How a rescue works | `5626:7535` | 1200×130 |
| Surplus is not expired | `5626:7548` | Alert/notice instance |
| Take part in the mission | `5626:7550` | CTA band 1200×108 |

### Help centre

`5626:7580` · 1440×1291 · `screens/help-centre.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · guest | `5626:7581` | |
| Page introduction | `5626:7586` | 1200×175 |
| Frequently asked questions | `5626:7594` | Heading |
| Subtitle | `5626:7595` | "A few things to know before your next food rescue." |
| SAYANG FAQ | `5626:7596` | Bootstrap accordion, 1200×424 |
| Footer + legal | `5626:7598`, `5626:7618` | |

---

## Buyer screens

### Buyer dashboard

`5626:8094` · 1440×1920 · `screens/buyer-dashboard.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · buyer | `5626:8095` | Logo + buyer links + account name + Logout |
| Breadcrumb | `5626:8100` | Home / Dashboard |
| Welcome back, Ana. | `5626:8101` | 48 px heading |
| Intro | `5626:8102` | |
| Available surplus food | `5626:8104` | Heading + subtitle |
| Featured food | `5626:8106` | 4 cards, 1200×241 |
| Browse all food | `5626:8111` | Button |
| Recent reservations | `5626:8113` | Heading + scope text |
| Sisig reservation | `5626:8115` | 1200×313 card (expanded) |
| Pastry reservation | `5626:8118` | 1200×239 card |
| View all reservations | `5626:8120` | Button |

### Browse food

`5626:7682` · 1440×1746 · `screens/browse-food.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · buyer | `5626:7683` | |
| Breadcrumb | `5626:7688` | Browse food |
| Good food, not gone to waste. | `5626:7689` | 48 px heading |
| Intro | `5626:7690` | |
| Available listings grouped by store | `5626:7702` | 1200×1010 — store groups with listing cards |
| Availability note | `5626:7723` | |
| Footer + legal | `5626:7725`, `5626:7745` | |

### Food details

`5626:7747` · 1440×1494 · `screens/food-details.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · buyer | `5626:7748` | |
| Breadcrumb | `5626:7753` | Browse food / Lutong Bahay Kitchen / Food details |
| Title | `5626:7754` | "Sizzling sisig rice meal" (48 px) |
| Store | `5626:7755` | "Lutong Bahay Kitchen" (muted) |
| Meal details and order | `5626:7757` | 1200×667 — description, allergens, quantity, pickup window, price + reserve CTA |
| Pickup and safety notice | `5626:7773` | Bootstrap alert, 1200×56 |
| Footer + legal | `5626:7775`, `5626:7795` | |

### Reservation checkout

`5626:7443` · 1440×1290 · `screens/reservation-checkout.png`

Two-column checkout: main 744 px + summary 424 px, 32 px gutter, inside 1200 px.

| Section | Node | Contents |
|---|---|---|
| Navigation · buyer | `5626:7444` | |
| Purchase heading | `5626:7449` | "Reservation checkout" + subtitle |
| Shield icon | `5626:7452` | 80×80 trust badge |
| Main details | `5626:7454` | 744×656 |
| — Pickup contact | `5626:7455` | Recipient details + form (`5626:7458`) |
| — Pickup window | `5626:7459` | Store + date selector (`5626:7463`) + daily window note |
| — Payment method | `5626:7465` | "Pay when you pick up" (selected radio `5626:7467`) |
| Order summary | `5626:7469` | 424×684 — item, qty, totals, confirm CTA |
| Footer + legal | `5626:7479`, `5626:7499` | |

### Reservation confirmation

`5626:7797` · 1440×1655 · `screens/reservation-confirmation.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · buyer | `5626:7798` | |
| Success icon | `5626:7803` | `check-circle` 48×48 |
| Your meals are reserved! | `5626:7804` | 48 px heading |
| Thank-you copy | `5626:7805` | |
| Pickup code · SYG-1128-024 | `5626:7806` | 1200×162 highlight block |
| Confirmed food and pickup | `5626:7811` | 1200×442 |
| Ready for pickup? | `5626:7818` | Heading |
| Pickup checklist | `5626:7819` | 1200×64 |
| Next actions | `5626:7829` | Buttons |
| Late notice | `5626:7832` | |

### My reservations

`5626:7856` · 1440×1727 · `screens/my-reservations.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · buyer | `5626:7857` | |
| Breadcrumb | `5626:7862` | Home / My reservations |
| Your next good meal. | `5626:7863` | 48 px heading |
| Intro | `5626:7864` | |
| Reservation status filters | `5626:7866` | Button group, 1200×38 |
| Your reservations | `5626:7872` | Heading |
| Sisig reservation | `5626:7873` | 1200×313 |
| Pastry reservation | `5626:7876` | 1200×239 |
| Margherita reservation | `5626:7878` | 1200×239 |
| Support note | `5626:7880` | Contact-the-store line |

---

## Store screens

### Store dashboard

`5626:7904` · 1440×1642 · `screens/store-dashboard.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · store | `5626:7905` | Store links + account name + Logout |
| Eyebrow | `5626:7910` | STORE DASHBOARD |
| Dashboard introduction | `5626:7911` | 1200×88 |
| Today at a glance | `5626:7917` | 4 stat cards, 1200×130 |
| Listing section heading | `5626:7922` | 1200×38 |
| Food listing columns | `5626:7925` | Table header |
| Sisig listing row | `5626:7932` | Table row incl. actions |
| Listing help note | `5626:7939` | |
| Customer reservations | `5626:7941` | Heading + scope |
| Ana Santos reservation | `5626:7943` | 1200×205 |
| Marco Reyes reservation | `5626:7950` | 1200×157 |

### Store food listings

`5626:8144` · 1440×1213 · `screens/store-food-listings.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · store | `5626:8145` | |
| Breadcrumb | `5626:8150` | Store / Food listings |
| Dashboard introduction | `5626:8151` | Heading + primary "Add listing" action |
| Today at a glance | `5626:8157` | Stat cards |
| Listing section heading | `5626:8162` | |
| "Complete store listing scope" | `5626:8164` | Helper text |
| Food listing columns | `5626:8165` | Table header |
| Sisig listing row | `5626:8172` | Editable row |
| Help note | `5626:8179` | |

### Add / edit food listing

`5626:7978` · 1440×1589 · `screens/add-edit-listing.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · store | `5626:7979` | |
| Breadcrumb | `5626:7984` | Store dashboard / Food listings / Edit listing |
| Page title | `5626:7985` | Add / edit food listing (48 px) |
| Intro | `5626:7986` | |
| Listing editor and preview | `5626:7988` | 1200×898 — form (left) + live card preview (right) |
| Footer + legal | `5626:8031`, `5626:8051` | |

### Store reservations

`5626:8203` · 1440×1357 · `screens/store-reservations.png`

| Section | Node | Contents |
|---|---|---|
| Navigation · store | `5626:8204` | |
| Breadcrumb | `5626:8209` | Store / Reservations |
| Dashboard introduction | `5626:8210` | 1200×88 |
| Today at a glance | `5626:8216` | Stat cards, 1200×130 |
| All customer reservations · 2 | `5626:8221` | Heading |
| Scope text | `5626:8222` | "Today's pickups · Collect payment in person…" |
| Ana Santos reservation | `5626:8223` | 1200×205 |
| Marco Reyes reservation | `5626:8230` | 1200×157 |

---

## Visual conventions worth matching

- **Prices**: current price in success green with `₱`, original price struck
  through in grey 600 (`₱120 ~~₱240~~`), then "50% off · N meals available".
- **Cards**: white, `1px solid #DEE2E6`, radius `0.5rem`, no shadow; caption bar
  at the bottom uses `#F8F9FA`.
- **Primary action**: solid success green with white text; secondary is an outline
  button in success green.
- **Reservation cards**: first card is expanded (shows pickup code, items, actions),
  later cards are collapsed with a summary row.
- **Status filters**: Bootstrap button group, uppercase-ish small labels.
- **Empty image slots**: hero/product images are empty rectangles in the mockup —
  they denote image placeholders, not finished art.
