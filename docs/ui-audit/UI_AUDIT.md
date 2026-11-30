# Reasonic — Live UI/UX & Frontend Architecture Audit

**Audit Date:** 2026-11-29  
**Live Target:** `http://localhost:12500/` (read-only inspection, zero mutating actions triggered)  
**Frontend Source Audited:** `C:\Code\reco-cle-ai\src\client\` (Angular `^21.2.0` + Angular Material `^21.2.8` + SCSS)  
**Artifacts:** Screenshots `01`–`07` saved in `docs/ui-audit/screenshots/`

---

## 1. Executive Verdict

> **Critical Baseline Finding:** Although parts of the codebase, docs (`phase22-small-ui-fixes-plan.md`), and redesign assumptions still refer to a dark theme, the **live running Reasonic app is currently light-themed** (`--reco-bg: #f4f4f8`, `--reco-surface-0: #ffffff`, `color-scheme: light` in `styles.scss`). Several half-migrated dark-theme CSS remnants (white placeholder text on white surfaces, dark-backdrop overlays, neon RGBA tints) are actively fighting the light palette.

### Keep (Brand Equity)
- **Cyan → Magenta Spectral Signature (`#0097c4` → `#c8006b`):** The horizontal gradient on the `Reasonic` wordmark, `"WHAT I HEAR IN YOUR WORDS"` header, and `Musical Diary` modal title gives the product a distinctive synesthetic audio identity rather than generic SaaS blue.
- **Audio Hardware Metaphors:** The waveform pill logo (`logo.png`), the animated 4-bar equalizer (`.music-bars`), the session memory bar (`1/25`), and the poetic music-themed loading phrases (`"Holding the note"`, `"Hovering on the fermata"`) give Reasonic unmistakable soul.
- **Editorial Typewriter Voice (`Courier Prime`) + Split-Pane Workspace:** Pairing an opinionated radio-DJ/critic voice in a monospace chat stream on the left with visual album-art crates on the right via a draggable divider is the exact right mental model for conversational music discovery.
- **Zero-Friction Prompt-Set Personas & Mood Re-Sends:** Switching personas (`Talk Radio DJ`, `Crate Digger Radio DJ`, `Music Researcher`) directly in the header and re-spinning any user prompt across 9 moods (`Normal` → `Psychedelic`) is a genuine power-user differentiator.
- **Musical Diary Two-Pane Concept:** Pairing a month calendar with cyan active-day highlights alongside a distraction-free literary journal entry feels intimate and uniquely Reasonic.

### Fix (Dated / Cluttered / Broken)
- **Theme Identity Crisis & Severe Contrast Failures:** Discovery cards are dimmed to `opacity: 0.22` (dropping text contrast to **1.19:1–1.48:1**, functionally unreadable). White text on `#0097c4` user bubbles fails WCAG AA (**3.37:1**), user timestamps hit **1.86:1**, and the `NORMAL` mood trigger sits at **2.09:1** in `9.3px` type.
- **Broken Semantic Color Mapping:** `styles.scss` defines `--reco-local: #0097c4` (cyan) and `--reco-discovery: #c8006b` (magenta), yet `suggestion-card.component.scss` never uses either variable—both local and discovery tiles get magenta borders, wasting the entire dual-accent color system.
- **Three-Font Collision & Angular Material Drift:** `index.html` loads **Inter**, **Roboto**, and **Courier Prime**. `mat.theme()` sets `typography: Roboto` while `body` sets `Inter`, causing Material selects, checkboxes, dialogs, and calendars to render in Roboto right beside Inter headings. Meanwhile legacy `--mdc-*` variables, `::ng-deep`, `ViewEncapsulation.None`, and `!important` overrides have piled up across components.
- **Card Grid Does Not Achieve 2×4 Density:** `.track-list` uses `repeat(auto-fill, minmax(200px, 1fr))`, which yields **3 oversized columns** (`263×383px`) at `1440×900` (only 6 cards above the fold out of 15) and clips row 2's footer actions completely at `1280×800`.
- **Single-Column Settings Scroll Tunnel + 3-Way Save Inconsistency:** The Settings modal stacks **11 sections / 27 controls** inside a narrow `560px` column, repeats `"Leave blank to use environment variable or default"` **24 times**, and silently mixes 3 persistence models (Active Voice = instant `localStorage`, Prompt Sets = instant DB CRUD with native `window.confirm()`, everything else = deferred `Save`).
- **Fixed-Height Musical Diary That Opens Blank:** Hardcoded `height: 440px` clips diary prose mid-line, and opening on the current calendar month (`NOV 2026`) when all 18 entries live in `MAY/JUN 2026` presents an empty calendar with no jump-to-latest cue.
- **Dated Composer Chrome & Dead Boilerplate:** A single-line `<input>` (which breaks `Shift+Enter` despite keydown checks) sits beside a heavy `56×56px` Material 2 FAB send button; 343 lines of unused Angular CLI boilerplate remain in `src/app/app.html`.

---

## 2. Extracted Design Token Inventory

### 2.1 Color & Surface Tokens (`src/client/src/styles.scss` + Component Hardcodes)

| Token / Source | Value | Where Used | Measured Contrast | Status / Issue |
|---|---|---|---|---|
| `--reco-bg` | `#f4f4f8` | Chat pane & message list bg | — | Cool off-white; `body` ignores it and uses `--mat-sys-surface` instead |
| `--reco-surface-0` | `#ffffff` | Header, right pane, input bar | — | Primary light surface |
| `--reco-surface-1` | `#f0f0f6` | Tile bg, active model bubble, mood menu, loading bubble | — | Causes gradient mismatch when paired with clamped fade (`surface-2`) |
| `--reco-surface-2` | `#e8e8f0` | Inactive model bubble, art placeholder, cache badge | — | Subtle 3-step light ramp (`#fff` → `#f0f0f6` → `#e8e8f0`) |
| `--reco-text` | `#1a1a2e` | Primary body text, diary prose | **17.06:1** on `#fff`, **14.00:1** on `#e8e8f0` | Pass (AAA) |
| `--reco-text-muted` | `#5c5c7e` | Tagline, hints, artist names, icons | **6.39:1** on `#fff`, **5.63:1** on `#f0f0f6` | Pass (AA) at 100% opacity; **1.36:1 FAIL** on dimmed discovery cards (`0.22`) |
| `--reco-text-disabled` | `#9898b8` | `.tile-album` on ALL cards, art placeholder icon | **2.46:1** on `#f0f0f6` | **FAIL (AA)** — disabled token misused for readable album metadata (**1.19:1** on discovery) |
| `--reco-primary` | `#0097c4` | User bubble fill, links, active outline, Settings title | **3.37:1** with `#fff` (both directions) | **FAIL (AA)** for normal text (`<18pt` / `<14pt bold`). Needs `#007B9E` (`4.85:1`) on light or `#22D3EE` on dark |
| `--reco-primary-dim` | `rgba(0, 151, 196, 0.10)` | Diary active day fill | — | Clean subtle tint |
| `--reco-accent` | `#c8006b` | Tile border, tile title, lyrics icon, Add-All button | **5.04:1** on `#f0f0f6` | Pass (AA) on light surface; **1.48:1 FAIL** on discovery (`0.22`); **3.30:1 FAIL** on dark copy overlay |
| `--reco-accent-dim` | `rgba(200, 0, 107, 0.10)` | Tile hover shadow, rate-limit banner | — | Notice `.tile--local` declares `box-shadow: 0 0 0 0 var(--reco-accent-dim)` (no-op) |
| `--reco-local` / `--reco-local-dim` | `#0097c4` / `rgba(..., 0.10)` | **UNUSED** | — | Dead token; local tiles hardcode `--reco-accent` |
| `--reco-discovery` / `--reco-discovery-dim` | `#c8006b` / `rgba(..., 0.10)` | **UNUSED** | — | Dead token; discovery tiles hardcode `rgba(200,0,107,0.28)` |
| `--reco-border` / `--reco-border-strong` | `rgba(0,0,0,0.10)` / `rgba(0,0,0,0.18)` | Dividers, bubbles, outlines | — | Clean on light theme |
| `--reco-error` / `--reco-warning` / `--reco-success` | `#c62828` / `#bf360c` / `#2e7d32` | Error banner, fallback chip | **5.62:1** / **5.24:1** / **5.13:1** | Pass (AA); `--reco-success` is defined but unused in SCSS |
| Hardcoded `#6b6b6b` @ `0.7` (`chat.component.scss:561`) | `rgba(107,107,107,0.7)` | Model bubble timestamp | **2.58:1** on `#e8e8f0` | **FAIL (AA)** + off-token neutral grey |
| Hardcoded `rgba(255,255,255,0.5)` (`chat.component.scss:556`) | White 50% on `#0097c4` | User bubble timestamp | **1.86:1** | **Severe FAIL (AA)** |
| Hardcoded `rgba(255,255,255,0.6)` (`mood-picker.component.scss:13`) | White 60% on `#0097c4` | `NORMAL` mood picker trigger | **2.09:1** | **Severe FAIL (AA)** |
| Hardcoded `rgba(255,255,255,0.28)` (`chat.component.scss:655`) | White 28% on `#ffffff` | Legacy `--mdc-outlined-text-field-input-placeholder-text-color` | **1.00:1** | **Dark-theme ghost bug** (only bypassed because M3 ignores legacy MDC token name) |
| Hardcoded `rgba(255,82,82,0.15)` / `rgba(255,46,190,0.3)` / `rgba(255,183,77,0.12)` | Neon dark-mode tints | Error, rate-limit, fallback banners (`chat.component.scss:245,622,631`) | — | Dark-theme leftovers; off-token |
| Hardcoded `rgba(0,0,0,0.55)` (`suggestion-card.component.scss:78`) | Dark overlay + `#c8006b` icon | Hover-only Copy button on art | **≤3.30:1** | Low contrast magenta-on-dark-scrim |

### 2.2 Typography Inventory

| Role | Font Family | Size | Weight | Line Height | File / Notes |
|---|---|---|---|---|---|
| Global UI (`--reco-font`) | `'Inter', sans-serif` | `14px` base | 400–700 | `1.5` | `styles.scss:6,74-76` |
| Material Components | `Roboto` | M3 defaults | 400–500 | M3 defaults | `styles.scss:51` (`typography: Roboto`) — **clashes with Inter** |
| Chat Bubbles (`--reco-font-bubble`) | `'Courier Prime', 'Courier New', Courier, monospace` | `0.9rem` (`14.4px`) | 400 (700 bold) | `1.7` | `chat.component.scss:438-440` — generous, readable, strong voice |
| Brand Title / Modal Titles | Inter | `1.1rem` (`17.6px`) | 600 | default | `chat.component.scss:44`, `settings-modal.component.scss:6` |
| Panel / Group Headers | Inter | `0.75rem`–`0.84rem` | 700 | default | Uppercase, `0.06em`–`0.08em` tracking |
| Tile Title / Artist / Album | Inter | `0.8rem` / `0.72rem` / `0.68rem` | 600 / 400 / 400 italic | default | Album at `10.9px` + `#9898b8` is too small and faint |
| Micro-labels (Memory, Timestamps, Cache Badge, Mood Trigger) | Inter | `0.58rem`–`0.62rem` (`9.3px`–`9.9px`) | 400–600 | `1`–`1.4` | **Sub-11px typography** hurts desktop readability |
| Diary Prose | Inter | `0.9rem` (`14.4px`) | 400 | `1.75` | Clean, airy reading comfort |

### 2.3 Radii, Shadows, Spacing & CSS Debt Inventory

| Category | Current Values Found | Audit Finding |
|---|---|---|
| **Border Radii** | `1px`, `2px`, `4px`, `6px`, `8px`, `10px`, `18px`, M3 pill/dialog (`28px`) | 8 distinct radii with no tokenized scale (`--radius-sm/md/lg`). |
| **Shadows** | Tile hover: `0 6px 20px var(--reco-accent-dim)`; Mood menu: `0 8px 24px rgba(0,0,0,0.25)`; M3 FAB & dialog elevations | Uncoordinated elevation system; mood menu shadow is harsh (`0.25` alpha) for a light UI. |
| **Spacing Scale** | Mix of `1px, 2px, 4px, 5px, 6px, 8px, 10px, 12px, 14px, 16px, 20px, 24px` | Ad-hoc spacing; no 4px/8px grid discipline (e.g., `5px`, `10px`, `14px`). |
| **`!important` & `::ng-deep` Debt** | **9 `!important` rules**, **5 `::ng-deep` selectors**, **1 `ViewEncapsulation.None`** | `chat.component.scss` (lines 91–107, 162, 189, 216), `suggestions-panel.component.scss` (line 76), `musical-diary-modal.component.scss` (lines 46, 85–95), `mood-picker.component.ts` (line 12). |
| **Copy-Paste & Dead Code** | 3 identical 25-line icon-button blocks (`.memory-bust-btn`, `.diary-btn`, `.settings-btn`); 343-line unused `app.html`; empty `app.scss`; broken `[innerHTML]` `strong` styling | `.message--model .message-bubble strong { color: var(--reco-primary); }` silently fails under Angular Emulated encapsulation, leaving bold entity names black in Screenshot 01. |

---

## 3. Screen-by-Screen Visual Critique

### Screenshot 01 — Default Desktop Split-Pane (`1440×900`)
![Default Desktop 1440x900](screenshots/01-main-desktop-1440.png)

- **Overall Impression:** Clean, recognizable two-pane radio-studio layout, but visibly light-mode with dated Material form chrome and stark legibility imbalances.
- **Header (`1440×72px`):**
  - The waveform logo + cyan→magenta `Reasonic` title reads well on the left, though `"The music hiding in your mind"` at `0.68rem` (`10.9px`) italic is very faint.
  - Because `https://geo.kamero.ai/api/geo` threw a browser CORS error during live capture, `.location-display` collapses invisibly, leaving a huge void in the middle of the header.
  - Right cluster packs `.prompt-set-selector` (`140px` fixed width—will truncate `"Crate Digger Radio DJ"`), a tiny `1/25` label (`9.9px`) beside an almost invisible `4px × 52px` progress bar (at `1/25`, the cyan fill is literally **2 pixels wide**), and three tight `28×28px` unlabelled icons (`delete_sweep`, `auto_stories`, `settings`). Placing the destructive **memory bust** icon 5px from **Musical Diary** with no divider or visual distinction invites misclicks.
- **Left Chat Pane (`581px` wide):**
  - User bubble (`#0097c4` solid fill) shows low-contrast white metadata (`NORMAL` at `2.09:1`, timestamp `04/06/2026 10:36` at `1.86:1`).
  - Active model bubble (`max-width: 78%`) has a `2px` cyan `outline` + `outline-offset: 2px` that cleanly signals which turn drives the right pane, **but** two CSS bugs show up directly in the screenshot:
    1. **Clamped fade mismatch:** Active bubbles switch background to `--reco-surface-1` (`#f0f0f6`), yet `.message-bubble--clamped::after` fades to `--reco-surface-2` (`#e8e8f0`), creating an awkward darker grey smudge above `Show More...`.
    2. **Broken bold accent:** `Gil Scott-Heron` and `The Revolution Will Not Be Televised` render black instead of `--reco-primary` cyan because Angular view encapsulation does not stamp `[innerHTML]` child tags.
  - Bottom composer pairs a tall boxy outlined single-line `<input>` with an unboxed lightbulb icon and a heavy `56×56px` grey disabled Material FAB that feels visually bolted on.
- **Right Recommendation Pane (`859px` wide):**
  - `"WHAT I HEAR IN YOUR WORDS"` gradient heading and `"ADD 7 TO CLEMENTINE"` pill align cleanly, though the icon uses a raster PNG (`clementine_addmore.png`) next to vector Material icons.
  - **Grid Density Mismatch:** Only **3 columns × 2 rows (6 cards)** appear above the fold out of 15 returned tracks—not 2×4 (8 cards).
  - **Discovery Tile Legibility Failure:** Cards 1, 3, and 4 (YouTube discovery tracks: *Gil Scott-Heron*, *Charles Mingus*, *Dead Kennedys*) are washed out to `opacity: 0.22`, making cover art look broken/ghosted and rendering titles/artists/albums virtually unreadable (`1.19:1–1.48:1`).

---

### Screenshot 02 — Laptop Viewport (`1280×800`)
![Laptop 1280x800](screenshots/02-main-laptop-1280.png)

- **Horizontal Squeeze:** Chat pane narrows to `512px` and recommendations to `763px`. The grid holds 3 columns, compressing tiles from `263×383px` to `231×351px`.
- **Aggressive Truncation:** Single-line `text-overflow: ellipsis` slices titles and album names immediately (`"The Revolution Will Not Be Tele..."`, `"Charles Mingus Presents Charles Ming..."`) with no `title` attribute or `matTooltip` to read the full string.
- **Vertical Fold Breakage:** At `800px` height, row 2 (`California Über Alles`, `London Calling`, `Oh Bondage! Up Yours!`) gets **sliced right through the card footer**, hiding the YouTube / Clementine / Genius action buttons below the fold. Users must scroll even to queue the 5th–6th tracks.
- **Composer Pressure:** The chat input shrinks to `~360px` of usable text width—already tight before Phase 21 adds a `Discuss | Recommend` toggle.

---

### Screenshot 03 — Chat Pane & Floating 9-Mood Picker (`1440×900`)
![Chat and Mood Picker](screenshots/03-chat-and-mood-picker.png)

- **What Works:** The floating `"CHANGE MY MOOD"` menu (`160×482px`) renders cleanly without viewport clipping, clearly highlights the active `Normal` state in magenta (`--reco-accent`) with a checkmark, and closes cleanly with `Escape`.
- **What Breaks / Feels Cluttered:**
  - The menu height (`482px` for 9 items at Material's default `48px` row height) covers more than half the chat column, obscuring the model narrative behind it. A compact `36px` density or 3×3 mood grid popover would cut height in half and make mood selection feel playful instead of like a desktop context menu.
  - **Zero Guardrail on Immediate Re-Send:** Clicking any mood immediately triggers `_executeRequest(originalText, mood)` (spending an LLM call and mutating history) with zero preview of what the mood means (despite 8 mood descriptions already existing in Settings!).
  - **Global Style Leak:** `MoodPickerComponent` uses `ViewEncapsulation.None` solely to style the `.mood-menu` overlay panel, leaking unscoped `.mood-trigger` and `.mood-check` rules across the entire app.

---

### Screenshot 04 — Recommendation Tile Detail & Hover State (`1440×900`)
![Recommendation Tile Detail](screenshots/04-recommendation-tile-detail.png)

- **Hover State Audit (`Mississippi Goddam`):**
  - Hovering elevates the card `-3px` with a soft magenta glow and reveals the `28×28px` Copy button at bottom-left of the cover art.
  - **Critical Visibility/Accessibility Bug:** The Copy icon is `#c8006b` (dark magenta) inside `rgba(0, 0, 0, 0.55)` over a dark green Nina Simone cover—nearly invisible visually (`≤3.30:1`), completely invisible until mouse hover (`opacity: 0`), and unreachable via keyboard focus (no `:focus-visible` rule).
- **Footer Icon Misalignment & Hit-Target Mismatch:**
  - Local cards render a `40×40px` Material `mat-icon-button` (Clementine) on the left and a bare `16×16px` `<a>` tag (Genius lyrics) on the right, making the bottom row taller on local cards than on YouTube cards (`YouTube` is a `16px` inline link), and giving Genius a tiny `16×16px` click target (well below WCAG 2.2's `24×24px` minimum and Material's `48×48px` target).
- **Residual Focus Ring Artifact:** Notice the raw browser yellow focus box around `NORMAL` in the chat bubble (returned focus after `Escape` closed the mood menu) because `.mood-trigger` lacks a custom `:focus-visible` ring.
- **Album-Art Failure State (Code Audit):** In `suggestion-card.component.html:15-18` & `.ts:21-23,46-48`:
  - All 15 live covers loaded cleanly (`263×263px`), so fallback wasn't triggered live, **but** inspecting the code reveals: (1) fallback is a sterile `#e8e8f0` square with a faint `#9898b8` `album` icon (zero artist/album typography or visual differentiation), and (2) `artFailed = signal(false)` never resets if `suggestion().albumArtUrl` changes on a reused component instance; also `suggestions-panel.component.html:42` tracks `@for` by `track.title + track.artist` with no delimiter or index fallback, which throws an Angular duplicate-track error if an LLM repeats a song.

---

### Screenshot 05 — Settings Modal Top (`1440×900`)
![Settings Modal Top](screenshots/05-settings-modal-top.png)

- **Strengths:** The `ACTIVE VOICE` 3-way segmented toggle (`llama3.1:8b` | `gemma4:e4b` | `gemini-2.5-pro`) with provider logos is clean, scannable, and immediately understandable.
- **Structural & Ergonomic Flaws:**
  - **3-Way Persistence Trap:** Clicking `ACTIVE VOICE` saves immediately to `localStorage`; clicking Edit/Delete/Create inside `PROMPT SETS` mutates SQLite immediately (with a jarring native `window.confirm()` on delete); toggling `Use User Location` / `Use Current Weather` or editing any of the 27 fields below only saves when clicking `Save`. Clicking `Cancel` leaves Voice and Prompt Set edits committed!
  - **Cramped Section Transitions:** At the bottom of the viewport, `+ Add Prompt Set` sits almost flush against `GEMINI (COSMIC VOICE)` because `.settings-group` elements outside `<form>` don't share the `gap: 20px` inside `.settings-form`.
  - **Subtle Typography Split:** `Settings` title uses Inter (`#0097c4`, 3.37:1 contrast), while the Material checkboxes, toggle labels, and `Cancel`/`Save` buttons render in Roboto.

---

### Screenshot 06 — Settings Modal Scrolled to Personalization (`1440×900`)
![Settings Modal Personalization](screenshots/06-settings-modal-personalization.png)

- **Severe Scroll Fatigue:** Look at the scrollbar thumb on the right edge—barely ~12% of the track height. Reaching `PERSONALIZATION` requires scrolling past **10 prior sections** including **8 stacked single-line Mood Annotation fields** (`Poetic` through `Psychedelic`), each rendered at full `56px` outlined height plus a `22px` hint line.
- **Hint Noise:** `"Leave blank to use environment variable or default"` is repeated **24 times** verbatim across the form instead of being stated once as a section subtitle or tooltip.
- **Input Truncation & Control Bugs:**
  - Single-line mood annotations (`"I'm in a minimalist mood — keep your response focused..."`) clip mid-sentence inside the `520px`-wide dialog.
  - `Avoid these artists` puts a `clear_all` icon button right beside the textarea in the exact same slot as `restart_alt` (Reset to default), with **no undo and no confirmation**—one accidental click wipes the user's curated ban list.
  - Code bug (`settings-modal.component.ts:223-226`): `fieldType()` returns `'text'` for `type: 'number'` fields, disabling numeric keyboards/spinners and native min/max validation.

---

### Screenshot 07 — Musical Diary Modal (`1440×900`)
![Musical Diary Modal](screenshots/07-musical-diary-modal.png)

- **Strengths:** Best visual breathing room in the app. The cyan circular highlights on May 2026's 17 active days communicate availability instantly, and the serif-free `14.4px / 1.75` Inter narrative is genuinely pleasant to read.
- **Observed UX Friction:**
  - **Empty-Month Landing Trap:** Because `mat-calendar` always opens on the current calendar month (`NOV 2026`), and all 18 active entries reside in `MAY/JUN 2026`, users initially land on a completely blank calendar with zero hint that 18 entries exist earlier in the year. Opening should auto-navigate to the **most recent active date's month** (or display a `"Jump to latest entry (Jun 2026)"` chip).
  - **Hard-Clipped Fixed Height (`440px`):** `.diary-layout` hardcodes `height: 440px` and `min-width: 680px`. In Screenshot 07, paragraph 2 slices awkwardly mid-line at the bottom edge with no scroll shadow/fade cue, leaving ~45% of the `900px` viewport height unused above and below the modal.
  - **Wasted Vertical Header Stack:** `SATURDAY, 30 MAY 2026` sits on row 1, then `CACHED` sits alone on row 2 (`gap: 10px`), pushing the actual diary prose down unnecessarily; placing `CACHED` inline next to the date saves 30px cleanly.
  - **Unguarded Regenerate Button:** Clicking the `refresh` icon immediately overwrites the cached diary entry with a fresh LLM call—no confirmation popover or "Regenerate?" tooltip warning.

---

## 4. Top 10 Prioritized UI/UX Issues

| Priority | Area | Observed Problem | Concrete Fix |
|---|---|---|---|
| **High (P1)** | **Discovery Tiles (`suggestion-card.component.scss:17-25`)** | Discovery cards dim `.tile-art` & `.tile-info` to `opacity: 0.22`, dropping text contrast to **1.19:1–1.48:1** (unreadable) and making album art look broken. | Remove `opacity: 0.22`. Differentiate Local vs. Discovery semantically: use `--reco-local` (cyan) badge/accent + Clementine action for local tracks, and `--reco-discovery` (magenta) dashed/subtle border + crisp `YouTube` pill at **full 100% text legibility** (or gentle `saturate(0.75)` on art only). |
| **High (P2)** | **Settings Modal Architecture (`settings-modal.component.html/ts`)** | 11 stacked sections / 27 controls in a `560px` scroll wall, 24 repeated hint strings, and 3 conflicting persistence models (instant `localStorage`, instant DB CRUD, deferred `Save`). | Refactor into a `780–840px` **left-rail tabbed modal** (5 tabs: *Voice & Context*, *Personalization*, *Prompt Sets*, *Moods*, *Providers & Paths*). Move the `"leave blank for default"` note to a single banner, replace `window.confirm()` with `MatDialog`, and surface explicit per-tab save states. |
| **High (P3)** | **Recommendation Grid Density (`suggestions-panel.component.scss:106-110`)** | `minmax(200px, 1fr)` renders only 3 columns (6 cards) at `1440×900` and clips row 2 action footers off-screen at `1280×800`. | Reduce card chrome/padding and tune grid formula to `repeat(auto-fill, minmax(175px, 1fr))` (4 columns at `1440px` = true **2×4 above the fold**), with `2-line` clamped titles (`-webkit-line-clamp: 2`) + `matTooltip` for overflow and compact `28px` footer bar. |
| **High (P4)** | **WCAG Contrast & Theme Ghosts (`styles.scss`, `chat.component.scss`, `mood-picker.component.scss`)** | User bubble (`#fff` on `#0097c4` = **3.37:1**), user timestamps (**1.86:1**), mood trigger (**2.09:1**), album text (**2.46:1**), and dark-theme white placeholder ghost (`rgba(255,255,255,0.28)`). | Commit cleanly to either a true **Dark Studio** theme (see Direction A/B, all pairs `≥5.7:1`) or darken light primary to `#007B9E` (`4.85:1`) with `≥0.85` alpha metadata text and `#5c5c7e` for album text. Purge all legacy `--mdc-*` dark-mode rgba ghosts. |
| **Medium (P5)** | **Tile Actions & Copy Accessibility (`suggestion-card.component.html/scss`)** | Hover-only Copy button (`opacity: 0`, `#c8006b` on dark scrim) is invisible on keyboard/touch and low-contrast; Genius link is a bare `16×16px` hit target misaligned with the `40×40px` Clementine button. | Standardize `.tile-footer` into equal `32×32px` icon buttons (or subtle tonal pill + icon cluster) with consistent `24px+` hit targets, move Copy into the footer or give it a crisp `#fff` icon on `rgba(11,14,20,0.82)` scrim revealed on both `:hover` and `:focus-within`. |
| **Medium (P6)** | **Musical Diary Landing & Sizing (`musical-diary-modal.component.ts/scss`)** | Opens on empty current month (`NOV 2026`) with no shortcut to active months; fixed `440px` height clips prose mid-line; `CACHED` badge wastes a row; unguarded Regenerate click. | Default `mat-calendar`'s `startAt` to the **latest active date**, add an active-month chip bar, change dialog height to `min(72vh, 640px)` with inline `CACHED` pill next to the date, and guard Regenerate with a lightweight confirm step. |
| **Medium (P7)** | **Header Ergonomics & Destructive Proximity (`chat.component.html/scss`)** | `140px` prompt selector truncates long names; `1/25` memory bar is 4px thin (2px visible fill); destructive `delete_sweep` sits 5px from Diary/Settings in `28×28px` targets; `window.confirm()` on bust. | Widen prompt selector to `180px` (`max-width: 220px`), upgrade memory VU bar to segmented LED/ticks (`8px` height), separate destructive memory bust inside a visual pill with a divider + `MatDialog` confirm, and raise icon hit targets to `36×36px`. |
| **Medium (P8)** | **Chat Bubble Bugs (`chat.component.scss:457-488`)** | `[innerHTML]` `<strong>` tags ignore scoped CSS (render black instead of cyan); active clamped bubble fades to wrong grey (`surface-2` on `surface-1`); `<input>` breaks multi-line `Shift+Enter`. | Apply `::ng-deep` (or global `.reco-markdown strong`) intentionally in `styles.scss`, match clamp gradient to `var(--bubble-bg)` custom property, and replace `<input>` with auto-growing `<textarea cdkTextareaAutosize maxRows="4">`. |
| **Low (P9)** | **Typography Split & CSS Debt (`styles.scss:51`, `mood-picker.component.ts:12`, `app.html`)** | `mat.theme()` uses Roboto while app uses Inter (3 Google Fonts loaded); `MoodPickerComponent` uses `ViewEncapsulation.None` (leaking styles + raw yellow focus ring); 343 lines of dead Angular boilerplate in `app.html`. | Set `typography: 'Inter'` in `mat.theme()`, drop Roboto from `index.html`, switch `MoodPickerComponent` to default encapsulation + `panelClass` in `styles.scss` with custom `:focus-visible`, deduplicate header icon-button classes, and delete dead `app.html`/`app.scss`. |
| **Low (P10)** | **Resilience & Edge-Case Polish (`suggestion-card.component.ts`, `suggestions-panel.component.html`, `geo-weather.service.ts`)** | `artFailed` never resets on URL change; `@for` tracks `track.title + track.artist` without separator/uniqueness; `fieldType()` maps `'number'` to `'text'`; `geo.kamero.ai` fails CORS silently leaving blank header space. | Reset `artFailed` via `linkedSignal`/`effect` on `albumArtUrl`, track `@for` by `$index + '-' + track.artist + '|' + track.title`, return `'number'` in `fieldType()`, build a gradient+initials cover fallback, and proxy geo lookup through the .NET API. |

---

## 5. Stress Test Against Upcoming Phases 21–24

### Phase 21 — `Discuss | Recommend` Mode Toggle
- **Where Current UI Breaks:**
  - At `1280×800`, `.pane--chat` is `512px` wide (`480px` inner). Subtracting the `56px` Send FAB, `40px` lightbulb button, and `24px` flex gaps leaves only **`360px`** for the input field. Inserting a `Discuss | Recommend` segmented toggle (`~170px`) inline on the same row collapses the input to **`<190px`**—unusable for natural prompts.
  - Visually, all model bubbles currently look identical unless active (`outline: 2px solid var(--reco-primary)`). Without a distinct style, discussion-only bubbles will confuse users wondering why the right-hand recommendation grid didn't update and why the rewind icon (`history`) is missing.
- **Recommended Structural Solution:**
  - **2-Row Unified Composer Shell:** Replace the single-row `.input-area` + oversized FAB with a single rounded composer card containing: (Row 1) an auto-growing `<textarea>` (`1–4` rows); (Row 2) a compact control bar with the `Recommend | Discuss` pill toggle on the left, prompt-suggestions lightbulb + compact `36px` rounded-square Send button on the right. Works down to `360px` chat width.
  - **Discussion Bubble Differentiation:** Give discussion-only turns a subtle neutral/slate dashed-left border (`border-left: 3px solid var(--reco-text-muted)`), a micro `DISCUSS` pill badge in the bubble header, and **omit `.rewind-btn` and `.message-bubble--active`**.
  - **Frozen Grid Signaling:** When `Discuss` mode is active, keep the right-pane 2×4 grid intact and render a slim sticky status strip under `.panel-header`: `[lock icon] Grid paused while discussing — switch to Recommend for new tracks` (with a 1-click `"Resume Recommend"` link), plus a subtle muted border around the panel so the freeze feels intentional rather than stalled.

### Phase 22 — Expanded Personalization
- **Where Current UI Breaks:**
  - Settings currently has **11 vertical sections and 27 controls** inside a `560px × 72vh` single column. Adding **Name**, **Preferred Genres** (multi-select/chips), **Taste Diversity Notes** (multiline textarea), and **Memory Window Controls** (sliders/numbers) pushes total form height past `~2,800px` and forces users to hunt past API keys and regex paths just to edit their musical taste profile.
- **Recommended Structural Solution:**
  - **Expand Dialog to `820px × 76vh` with a Left-Rail Tab Navigation (`180px` nav + `640px` pane):**
    1. **General & Voice** — Active Voice selector, Environmental Context toggles, Session Memory Window slider (`5–50` turns) + default track duration.
    2. **Personalization (Taste Profile)** — User Name, Preferred Genres (interactive `mat-chip-grid` + autocomplete), Taste Diversity Notes textarea, Avoided Artists (chip list or sortable textarea with confirmation on Clear All).
    3. **Prompt Sets** — Master-detail or expandable accordion cards (full-width `600px` prompt editor instead of squeezed `500px`).
    4. **Moods** — 2-column compact grid of the 8 mood annotations (cuts vertical height by 55%).
    5. **Providers & Integrations** — Gemini, Ollama, Last.fm, Clementine paths/thresholds, Recommendation min/max/cache caps.
  - **Unified Save Clarity:** Display an explicit `"Instant"` pill badge on controls that save immediately (or better, bring `Active Voice` under the single `Save` button and keep `Prompt Sets` explicitly labeled `"Changes to prompt sets save immediately"`).

### Phase 23 — Musical Diary v2 (Ban List + Few-Shot Voice Examples)
- **Where Current UI Breaks:**
  - `musical-diary-modal` is locked at `height: 440px` with a fixed 2-pane split (`300px` calendar + `flex: 1` narrative). There is **zero room** to drop a Ban List editor and a multi-item Few-Shot Voice Examples editor without breaking the reading experience. Meanwhile `DIARY_SYSTEM_INSTRUCTION` is currently buried in Settings (`AI Settings` group) far away from the Diary itself.
- **Recommended Structural Solution:**
  - **Promote Musical Diary to a `960px × 78vh` Tabbed Modal** with 2 clean header tabs right beside the title:
    - **Tab 1: `Entries` (Default)** — Responsive calendar (`290px`, auto-focused to latest active month + quick-jump month pills) + full-height scrollable journal reader with inline `CACHED` badge and guarded Regenerate menu.
    - **Tab 2: `Voice & Rules`** — Consolidates all diary authoring controls in one contextual workspace:
      1. **Diary Ban List:** Interactive chip-grid (`mat-chip-grid`) for banned clichés/phrases/topics with instant add-on-Enter and single-chip `×` removal (far cleaner and safer than raw newline textareas).
      2. **Few-Shot Voice Examples:** Collapsible accordion cards (`Example 1`, `Example 2`, `+ Add Example`), each containing a compact 2-field pair (`Listening Context / Day Summary` → `Desired Diary Voice Output`) with reorder/delete buttons and character-count indicators.
      3. **System Instruction (Optional Collapsible Drawer):** Relocate `DIARY_SYSTEM_INSTRUCTION` here from Settings so all Diary tuning lives together.

### Phase 24 — Connected Artists Star Graph
- **Part A — Adding `Explore` to Local 2×4 Tiles (Where It Breaks):**
  - On a `200px` (or `175px` 4-column) local card, `.tile-footer` currently holds Clementine Queue (left) + Genius Lyrics (right), with Copy hidden on the album art. Squeezing an `Explore` button with text into `.tile-footer` will wrap or collide with the Clementine icon on narrow cards.
  - **Fix:** Standardize local tile footers into a clean **2-zone action bar**:
    - **Left (Primary Actions):** Compact icon+pill `Queue` (Clementine icon) + tonal cyan icon-pill `Explore` (`hub` / `auto_awesome` icon, label `"Explore"` on `≥200px` cards, icon+tooltip below `200px`).
    - **Right (Secondary Utilities):** `28×28px` `Lyrics` icon + `28×28px` `Copy` icon (always visible at subtle opacity, 100% on hover/focus—eliminating the inaccessible art overlay).
- **Part B — Full-Canvas Radial Star Graph View (Where Split-Pane Breaks):**
  - Rendering a central seed node + **up to 24 outer track cards** + **icon-only midpoint relationship pills** cannot work inside the `60%` right pane (`~763–859px` wide): 24 cards around a single ring require a circumference of at least `24 × 150px = 3,600px` (`radius ≈ 573px`, diameter `>1,140px`). Squeezing them into `859px` creates catastrophic card overlap.
  - **Recommended Full-Canvas Star Graph Architecture:**
    1. **Canvas Mode Takeover:** Clicking `Explore` transitions the right pane into a **Full-Canvas Star Graph View** (overlaying the workspace below the main header or collapsing the chat pane into a `48px` expandable dock rail so the graph gets `100%` of `1440×828px` / `1280×728px`).
    2. **Two-Ring Concentric Radial Layout + Pan/Zoom:** Use an interactive zoomable/pannable SVG edge layer (`d3-zoom` / pointer pan-zoom) with an HTML/CSS overlay for crisp track cards. Place the **Seed Track/Artist** at `(0, 0)`, **Ring 1** (top 8 strongest connections) at radius `240px`, and **Ring 2** (remaining up to 16 connections) staggered angularly at radius `440px`—guaranteeing zero card overlap at default `fit-to-view` zoom while letting users zoom in to inspect any cluster.
    3. **Compact Outer Track Cards (`148×64px` horizontal mini-cards):** Thumbnail (`44×44px`) + 2-line Title/Artist + 2 micro icon buttons on hover/focus: **`Play`** (Clementine queue) and **`Find Equivalent`** (boomerang icon `u_turn_left` / `swap_horiz` that returns to chat/grid seeded with that artist/track), plus clicking the card re-centers the Star Graph on that artist!
    4. **Icon-Only Midpoint Relationship Pills (`24×24px` circular badges):** Positioned along each radial spoke at `45%` distance from center (staggered slightly on Ring 2 spokes to prevent collisions). Hovering or focusing a pill opens a crisp floating tooltip explaining the exact connection (`"Shared Producer: Brian Eno"`, `"Label Mate: 4AD"`, `"Influenced By"`, etc.) and highlights the connected spoke + outer card while dimming unrelated edges to `20%`.
    5. **Top Breadcrumb Trail (`44px` floating bar):** `← Back to Grid` button | `Nina Simone › Charles Mingus › Gil Scott-Heron` clickable breadcrumb chips for instant graph backtracking + zoom controls (`- / 100% / + / Fit`).
    6. **Collapsible 6-Icon Legend (Bottom-Left Floating Pill):** Shows the 6 relationship-type icons in a compact horizontal strip (expandable on hover/click to show icon labels and act as interactive **filter toggles** to isolate one relationship type at a time!).

---

## 6. Two Redesign Briefs (Ready for Google Stitch / Claude Design)

> **How to use these briefs:** Feed either Direction A or Direction B into Google Stitch / Claude Design together with screenshots `01-main-desktop-1440.png` through `07-musical-diary-modal.png`. Both briefs intentionally restore Reasonic's **Dark Cyan→Magenta Studio** aesthetic (resolving the current live app's accidental light-theme drift) while guaranteeing WCAG AA contrast (`≥5.7:1` across all text tokens) and full Phase 1–24 readiness.

---

### Direction A — Refine (Evolutionary)
**"Keep Reasonic's soul and split-pane muscle memory; elevate it to a crisp, high-contrast dark cyan→magenta desktop app ready for Phases 21–24."**

#### 1. Design Goals & Visual Direction
- Preserve the familiar **Header + Draggable Split-Pane (Chat Left / Crate Grid Right)** architecture so existing users feel immediately at home.
- Transition cleanly from the current half-migrated light theme to a **Deep Obsidian Dark Studio** surface palette where album artwork pops and the **Cyan (`#22D3EE`) → Magenta (`#F472B6` / `#FF4DA6`)** brand spectrum shines without harshness.
- Eliminate all dated Material 2 visual noise (heavy FABs, stacked 27-field dialogs, `0.22` opacity dimmed cards, 3-font clashes) in favor of tight, intentional **Angular Material M3** craft.

#### 2. Layout Rules & Viewport Behavior
- **Target Desktop Viewports:** `1440×900` (primary) and `1280×800` (minimum uncompromised laptop desktop); mobile `<768px` stacks vertically.
- **Top Header (`56px` fixed height):**
  - Left: Waveform pill logo (`32px`) + cyan→magenta `Reasonic` wordmark + compact inline tagline (hidden `<1280px`).
  - Center-right: Optional Location/Weather micro-pill (when available) + `190px` Persona/Prompt-Set dropdown + **Segmented VU Memory Meter** (`8px` tall, 10 micro-segments, cyan → amber → magenta) with `1/25` mono readout and a separated `32px` Clear Memory icon button.
  - Far-right: Separated utility cluster (`36×36px` targets) for **Musical Diary** (`auto_stories`) and **Settings** (`settings`).
- **Split-Pane Workspace (`calc(100vh - 56px)`):**
  - Default split: **36% Chat Left** (`min 340px`) | **`6px` Draggable Handle** with subtle grab dots | **64% Recommendations Right** (`min 420px`).
  - **2×4 Recommendation Grid (Right Pane):** `grid-template-columns: repeat(4, minmax(170px, 1fr))` at `1440px` (collapsing to `repeat(3, 1fr)` below `1200px` or narrow pane drag). Cards target `~205×295px` so **2 full rows × 4 columns (8 cards)** fit completely above the fold at `1440×900` and `2×3` fits with full footers visible at `1280×800`.
- **Chat Composer (Phase 21 Ready):** 2-row rounded container (`12px` radius) docked at bottom of chat pane: auto-growing textarea (`1–4` rows) above a slim action strip containing the `Recommend | Discuss` segmented pill (left), Prompt Ideas lightbulb + `36×36px` rounded-square Send button (right).
- **Modals (Phases 22–23 Ready):**
  - **Settings Modal:** `820px × 76vh` with `180px` left-rail navigation tabs (*Voice & Context*, *Personalization*, *Prompt Sets*, *Moods*, *Providers & Paths*) and a sticky footer.
  - **Musical Diary Modal:** `940px × 76vh` with top segmented tabs (`Entries` | `Voice & Rules`). `Entries` pairs a `290px` calendar (auto-landed on latest active month) with a spacious journal canvas; `Voice & Rules` houses the Ban List chip editor + collapsible Few-Shot Voice Example cards.
- **Star Graph View (Phase 24 Ready):** Triggered by clicking `Explore` on any local tile; expands over the workspace below the `56px` header (with a `← Back to Split View` breadcrumb bar), rendering a zoomable two-ring radial canvas (seed center + 8 inner + 16 outer compact `148×64px` cards, `24px` icon-only midpoint pills with hover tooltips, and a bottom-left 6-icon filter legend).

#### 3. Component Hierarchy
```text
AppShell
├── TopHeader (56px)
│   ├── BrandMark (WaveformLogo + GradientTitle)
│   ├── ContextPill (Location / Weather)
│   ├── PromptSetSelect (190px)
│   ├── VuMemoryMeter (SegmentedBar + Counter + BustDialogTrigger)
│   └── UtilityActions (DiaryModalTrigger + SettingsModalTrigger)
├── WorkspaceStage
│   ├── SplitDiscoveryView (default)
│   │   ├── ChatPane (36%)
│   │   │   ├── MessageStream
│   │   │   │   ├── UserBubble (Cyan tonal surface + MoodChipPopover[3x3 grid] + Timestamp)
│   │   │   │   ├── RecommendModelBubble (Courier Prime + Cyan bold entities + RewindBtn + ExpandToggle)
│   │   │   │   └── DiscussModelBubble (Slate left-bar + "Discuss" pill, NO RewindBtn)
│   │   │   └── UnifiedComposer (AutoGrowTextarea + [Recommend|Discuss] + IdeasMenu + SendBtn)
│   │   ├── ResizeDivider (6px interactive handle)
│   │   └── CratePane (64%)
│   │       ├── CrateHeader (Title + MusicBars + FrozenBanner[when Discussing] + AddAllPill)
│   │       └── TrackGrid (4-col desktop / 3-col laptop)
│   │           └── TrackTile (1:1 CoverArt + Local/Discovery Badge + 2-line Title + Artist/Album + 4-Slot Footer [Queue/YouTube, Explore, Lyrics, Copy])
│   └── StarGraphCanvas (Phase 24 full-canvas takeover)
│       ├── GraphBreadcrumbBar (BackToGrid + ArtistTrail + ZoomControls)
│       ├── RadialStage (SVG Spokes + MidpointIconPills + SeedNode + 2-Ring OuterTrackCards[Play + Boomerang])
│       └── SixIconLegend (Bottom-left collapsible filter bar)
├── SettingsDialog (820px left-rail tabbed modal)
└── MusicalDiaryDialog (940px 2-tab modal: Entries | Voice & Rules)
```

#### 4. Target `DESIGN.md` Token Constraints (Direction A — Dark Cyan→Magenta)
- **Surfaces:** `--bg-canvas: #0B0E14`, `--surface-0: #10141D` (header/panes), `--surface-1: #151A24` (cards/bubbles), `--surface-2: #1E2534` (elevated inputs/menus), `--border-subtle: rgba(255,255,255,0.08)`, `--border-strong: rgba(255,255,255,0.16)`.
- **Text (All WCAG AA Verified):** `--text-primary: #F1F5F9` (**15.9:1** on surface-1), `--text-secondary: #94A3B8` (**6.8:1** on surface-1), `--text-muted: #64748B` (decorative/placeholders only).
- **Brand & Track Semantics:**
  - `--accent-cyan / --track-local: #22D3EE` (**9.64:1** on `#151A24`; text-on-cyan `#0B0E14` = **10.69:1**)
  - `--accent-magenta / --track-discovery: #F472B6` (**6.58:1** on `#151A24`; highlight `#FF4DA6` = **5.70:1**)
  - `--brand-gradient: linear-gradient(90deg, #22D3EE 0%, #FF4DA6 100%)`
  - **Rule:** Local tiles carry a `1px` cyan border + crisp `"In Library"` micro-dot; Discovery tiles carry a `1px` muted magenta border + full `100%` text opacity (never `opacity: 0.22`).
- **Typography:** Single UI family **`Inter`** (`mat.theme` typography set to `Inter`; Roboto dropped) + **`Courier Prime`** exclusively for AI/user conversation bubbles. Minimum font size **`11px` (`0.6875rem`)**—zero sub-11px labels.
- **Scale & Geometry:** Strict `4px` spacing grid (`4 / 8 / 12 / 16 / 20 / 24`); radii `--radius-sm: 6px`, `--radius-md: 10px`, `--radius-lg: 14px`, `--radius-pill: 999px`; focus rings `2px solid #22D3EE` with `2px` offset on all interactive elements.

---

### Direction B — Reimagine (Modern Studio)
**"Rethink Reasonic from first principles as a sleek 2026 desktop audio-discovery workstation—closer to Ableton / Linear / Roon ARC than a traditional chat-and-grid web app."**

#### 1. Design Goals & Visual Direction
- Treat Reasonic not as a "chatbot with a sidebar" or "two modals bolted onto a header", but as a **dedicated Desktop Listening Studio** built around four first-class studio views (**Discover**, **Star Graph**, **Musical Diary**, and **Taste & Studio Config**) unified by a slim persistent **Left Studio Rail** and a **Bottom Clementine Transport/Queue Bar**.
- Elevate album artwork and sonic storytelling: moody carbon-black canvas (`#090A0F`), translucent glass control strips (`backdrop-filter: blur(12px)`), tactile hardware-inspired VU meters, crisp tabular numerals (`font-variant-numeric: tabular-nums`), and electric cyan (`#38E8FF`) / neon rose-magenta (`#FF55B8`) instrument indicators.
- Promote **Musical Diary** and **Taste Profile/Settings** from cramped modals into full-bleed studio workspaces so Phase 22 (Personalization) and Phase 23 (Ban List + Few-Shot Voice Examples) breathe effortlessly.

#### 2. Layout Rules & Viewport Behavior
- **Workspace Shell (`100vw × 100vh`, zero page scroll):**
  - **Left Studio Rail (`64px` icon rail, expandable to `200px`):** Top Reasonic waveform emblem; 4 primary studio mode icons with active cyan indicator bar:
    1. **Discover** (Split Conversation + Crate View)
    2. **Star Graph** (Full-Canvas Radial Artist/Track Constellation, shows active seed badge when loaded)
    3. **Musical Diary** (Full-Workspace Split Journal + Voice Studio)
    4. **Studio & Taste** (Full-Workspace Settings & Personalization Console)
    Bottom of rail: Active AI Voice badge (`Gemini 2.5` / `Gemma 4` / `Llama 3.1` quick-switcher popover) + Environmental Context indicator (City/Weather dot).
  - **Compact Studio Top Bar (`48px`):** Contextual to the active view. In **Discover**, displays Persona/Prompt-Set switcher pill + interactive **Hardware VU Memory Strip** (showing `1/25` + segmented LEDs + inline `"Reset Session"` button inside a safe popover) + grid density toggle (`Grid` / `Compact List`).
  - **Main Studio Canvas (`flex: 1`):**
    - **Discover View:** Asymmetric **38% Listening Log (Chat) | 62% Vinyl Crate (2×4 Grid)** with draggable divider. Conversation reads like a sleek editorial broadcast transcript (subtle left accent rules instead of heavy cartoon bubbles, compact hover-revealed action bar for `Rewind` and `Mood` 3×3 matrix popover) paired with a floating glass bottom **Command Composer** (`Recommend | Discuss` mode switch + auto-grow textarea + prompt-starter chips).
    - **Crate Cards:** Sleek dark glass vinyl sleeves (`4` columns at `1440px`, `3` at `1280px`) with subtle hover lift, crisp `LOCAL` (cyan dot) vs. `DISCOVERY` (magenta dot) top-right micro-pill, full-legibility metadata, and a unified bottom hardware action strip (`Queue`, `Explore` star icon, `Lyrics`, `Copy`). When `Discuss` mode is active, a sleek top glass banner (`"Crate Locked — Discussion Mode"`) slides in without hiding tracks.
    - **Star Graph View (Phase 24 Native Workspace):** Full-bleed dark-canvas constellation with concentric orbital guides (`rgba(255,255,255,0.04)`), central glowing album-art seed node, up to 24 outer horizontal mini-cards arranged in 2 collision-free rings, luminous cyan/magenta radial spokes carrying `24px` icon-only relationship pills (rich hover cards on hover/focus), persistent top **Breadcrumb Trail** + zoom/reset toolbar, and bottom-left interactive **6-Icon Filter Legend** that dims non-matching edges in real time. Clicking `Find Equivalent` boomerangs straight back to **Discover** with the selected track seeded in the composer!
    - **Musical Diary View (Phase 23 Native Workspace):** 3-column or 2-mode full-canvas editorial studio: left `280px` calendar + year/month jump pills, center literary journal reader (generous `68ch` measure, typography-first, inline `Cached` pill + safe Regenerate popover), and right collapsible `360px` **"Voice & Rules" Studio Drawer** housing the Ban List tag cloud and Few-Shot Voice Example cards right next to the diary output so users can tune voice and preview results side-by-side.
    - **Studio & Taste View (Phase 22 Native Workspace):** Clean 2-column dashboard with sticky left section index (*Taste Profile & Personalization*, *Prompt Personas*, *AI Voices & Moods*, *Integrations & Library*), interactive genre chips, visual memory-window slider, and a floating `"Unsaved changes — Discard / Save"` toast bar when dirty.
  - **Bottom Clementine Strip (`40px` slim utility bar):** Shows live Clementine connection status dot, count of local matches in current crate, one-click **`Queue All 7 Local Tracks`** CTA, and live snackbar/queue confirmation readout (replacing ephemeral floating toasts).

#### 3. Component Hierarchy
```text
StudioShell
├── StudioRail (64px)
│   ├── WaveformBrandIcon
│   ├── ModeNav (Discover | StarGraph | MusicalDiary | StudioSettings)
│   └── RailFooter (QuickVoiceSwitcherPopover + GeoWeatherStatus)
├── MainColumn
│   ├── ContextTopBar (48px — swaps per active studio mode)
│   ├── StudioCanvas (Router / Signal-switched full-height view)
│   │   ├── DiscoverWorkspace (EditorialChatStream + UnifiedComposer[Recommend|Discuss] + 2x4 VinylCrateGrid)
│   │   ├── StarGraphWorkspace (BreadcrumbToolbar + PanZoomRadialCanvas[Seed + 24 Cards + MidpointIconPills] + 6IconFilterLegend)
│   │   ├── DiaryWorkspace (CalendarRail + 68ch EditorialReader + Collapsible Voice&RulesDrawer[BanList + FewShotCards])
│   │   └── StudioConfigWorkspace (StickyIndex + TasteProfile + PromptPersonas + Voices/Moods + Integrations + DirtySaveBar)
│   └── ClementineTransportStrip (40px — StatusDot + LocalCount + QueueAllBtn + LiveFeedback)
```

#### 4. Target `DESIGN.md` Token Constraints (Direction B — Modern Audio Studio)
- **Surfaces:** `--studio-bg: #090A0F` (deep carbon canvas), `--studio-rail: #0D0F17`, `--studio-surface-1: #12151E` (cards/drawers), `--studio-surface-2: #1A1F2C` (elevated controls/hover), `--studio-glass: rgba(18, 21, 30, 0.78)` with `blur(12px)`, `--studio-hairline: rgba(255, 255, 255, 0.07)`.
- **Text (All WCAG AA Verified):** `--studio-text: #F5F7FA` (**18.43:1** on `#090A0F`), `--studio-text-muted: #9CA3AF` (**7.18:1** on `#12151E`), `--studio-text-subtle: #6B7280` (metadata dividers/icons).
- **Instrument Accents:**
  - `--signal-cyan: #38E8FF` (Local library, active selection, primary CTAs; **12.29:1** on `#12151E`; `#090A0F` on cyan = **13.33:1**)
  - `--signal-magenta: #FF55B8` (Discovery tracks, Star Graph exploration, active mood; **6.29:1** on `#12151E`)
  - `--signal-error: #F87171` (**6.59:1**), `--signal-warn: #FBBF24` (**10.92:1**), `--signal-ok: #34D399` (**9.48:1**)
- **Typography:** **`Inter`** (UI, headings, cards, diary prose at `68ch` measure) + **`JetBrains Mono`** or **`Courier Prime`** (AI broadcast narrative, timestamps, VU counters `1/25`, prompt editors, tabular numbers). Scale: `11px` micro-badges (hard floor), `12px` metadata, `13px` dense controls, `14px` body, `15px` broadcast/diary prose, `18px` view titles.
- **Motion & Interaction:** Fast studio snappiness (`120ms ease-out` hover/focus, `220ms cubic-bezier(0.2, 0.8, 0.2, 1)` drawer/graph transitions), `prefers-reduced-motion` respected on VU bars and radial node entry, universal keyboard shortcuts (`Ctrl+K` focus composer, `Tab` toggle Discuss/Recommend, `Esc` exit Star Graph back to crate).
