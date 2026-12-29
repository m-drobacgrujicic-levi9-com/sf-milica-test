# Spec: Redesign the Invoice CSV checker page (layout, drop zone, states, summary tiles, error table)

## Summary

The Invoice CSV checker (`index.html`, `src/page.css`, `src/page.js`) works but looks dated: a plain heading, a bare
button next to a separate drop box, a bulleted summary and a bordered table. Finance users who check an invoice export
cannot see at a glance where to put the file or whether the file is good. This work item is a visual and usability
redesign only: a card layout with a header, one large drop zone, clear loading, error and success states, summary tiles
with one chip per rule, and a zebra error table with a sticky header and rule badges. The checking logic
(`src/invoice-validator.js`), the messages and the numbers do not change. The sample file still gives 14 / 6 / 8.

- **Decision needed (Q-01)**: the title says "Add export, filtering and delimiter detection", but the body, tasks D1 to D6
  and its acceptance criteria describe the redesign and put export, filtering and delimiter handling out of scope ("see
  Issue 2"). The spec is written for the body (recommended answer of Q-01). If the requester wants the features instead,
  the spec is rewritten. D6 (dark mode, print stylesheet) is left out so the work fits one pull request (A-02).
- **Revision**: after the spec score, the structure and rendering parts of the drop zone, the states, the tiles and
  chips, and the table are now unit criteria (AC-04, AC-06, AC-07, AC-09). They run `src/page.js` in the Jint engine the
  tests already use, against a small fake DOM (A-10). Only the look in a real browser stays manual (AC-12, AC-13).
  AC-08 now also checks the dark number colour `#1a1a1a`. The title/body conflict is now Q-01, no longer an assumption.
- **Risks**: the reduced-motion rule must override the spinner's own animation, so it uses `!important` (AC-05). Inline
  SVG must not carry `style` attributes, because the Content-Security-Policy (`style-src 'self'`) blocks them (AC-11).
- **Dependencies**: none on other work, systems or data. People: the requester answers Q-01 before planning, and a
  person runs the manual checks "style walk" and "accessibility check" before sign-off.
- **Impact on data, security and privacy**: none new. Nothing is stored, nothing is sent, the CSP stays as it is, and
  values from the file are still set as text only (THR-01, AC-09, AC-11).
- **Size**: one pull request, built in this order, with each step tested and mergeable: (1) the render test harness
  (A-10) on today's page; (2) D1 and D2: layout, header and drop zone (AC-02 to AC-04); (3) D3 and D4: states, tiles and
  chips (AC-05 to AC-07); (4) D5: the error table (AC-08, AC-09); (5) the contrast and source tests (AC-10, AC-11) and
  the README's "Look" and "Try it with the sample" sections (A-09).
- No system spec, roadmap, glossary, decision or living capability spec exists in `/specs`. This work item starts the
  capability `page-layout`.

## User stories

- **US-1 (P1)**: As a finance user, I want one obvious place to drop or choose my CSV, so that I start the check
  without looking for the control.
- **US-2 (P1)**: As a finance user, I want the result shown as tiles, rule chips and a readable table, so that I can
  see at a glance whether the file is good and which rules failed.
- **US-3 (P1)**: As a keyboard, screen reader or motion-sensitive user, I want the new page to work with the keyboard,
  meet WCAG AA contrast and respect reduced motion, so that the redesign does not shut me out.
- **US-4 (P1)**: As a finance user, I want exactly the same check results as before, so that the redesign does not
  change what goes to accounting.
- **US-5 (P2)**: As a finance user on a phone, I want the page to fit a narrow screen, so that I can check a file away
  from my desk.

## Acceptance criteria

Terms (the same words as the earlier work items and the page):
- **drop zone**: the one large area (`#drop-area`) that takes a dropped file and holds the browse button.
- **browse button**: the `<label class="button" for="file-input">` with the text `browse`, the orange call to action.
- **tile**: one box of the summary with a label and a number: `Total rows`, `Valid rows`, `Rows with errors`.
- **rule chip**: one small box per rule in the summary with the rule name and its error count.
- **rule badge**: the rule name in the Rule column of the error table, shown as a bordered label.
- **render harness**: the unit test helper of A-10 that runs `src/invoice-validator.js` and `src/page.js` in Jint
  against a fake DOM and a fake `FileReader`, and lets the test choose or drop a file and read the `#result` tree.
- The rule names and messages are those of `InvoiceCsv.RULES` and the validator, unchanged.

- **AC-01** (check: unit): Given `samples/sample-invoices.csv`, when `dotnet test --nologo` runs, then every test
  passes, `SampleFileTests` still gives 14 total rows, 6 valid rows, 8 rows with errors and errors per rule of 3
  (Required field), 2 (Duplicate invoice number), 3 (Date format), 1 (Numeric value) and 1 (Totals check), and the
  diff of this work item has no line in `src/invoice-validator.js`. (PL-07)
- **AC-02** (check: unit): Given `index.html` and `src/page.css`, when a test reads them, then `<main>` holds one
  element with class `card`; a `<header>` inside it holds an inline `<svg>` with `aria-hidden="true"` and
  `focusable="false"`, the `<h1>` `Invoice CSV checker` and the privacy line `The file stays on this computer. It is
  checked in your browser and is never sent anywhere.` (text unchanged); `body` has background `#f4f6f9` and `.card`
  has background `#fff`. (PL-01)
- **AC-03** (check: unit): Given `index.html`, when a test reads it, then there is exactly one element with id
  `drop-area`, and it contains an inline upload `<svg aria-hidden="true" focusable="false">`, the text
  `Drag your CSV here or`, the browse button (text `browse`, class `button`, `for="file-input"`) and an element
  `id="file-limits"` with the text `.csv files only, up to 10 MB`; `#file-input` keeps `accept=".csv"` and has
  `aria-describedby="file-limits"`; the page has no element with class `chooser` and no second file control; and the
  shared button rule still has background `#b35900` and colour `#fff` (`PageStyleTests.AC01_shared_button_rule`
  passes). (PL-02)
- **AC-04** (check: unit): Given `src/page.css` and the render harness, when the tests run, then `.drop-area.over` has
  `border-color: #0b4f9c` and `background: #e6f0fb`; the rule for `input[type="file"]:focus-visible + .button` has
  `outline: 3px solid #0b4f9c` and `outline-offset: 2px`; and in the harness a `dragover` event on `#drop-area` adds the
  class `over` and calls `preventDefault`, a `dragleave` removes it, and a `drop` of the sample file removes it and shows
  the sample result of AC-07. (PL-02, PL-06)
- **AC-05** (check: unit): Given `src/page.css`, when a test reads it, then it has: a `.spinner` rule with an
  `animation` that uses `@keyframes spin`; a `.message-error` rule with colour `#8a1c1c`, background `#fdecea` and a
  `border-left`; a `.banner-success` rule with colour `#0b5d1e` and background `#e7f4ea`; and inside
  `@media (prefers-reduced-motion: reduce)` exactly one rule, with the selectors `*`, `*::before`, `*::after`, that
  sets `animation: none !important` and `transition: none !important`. Every `transition` outside that block is at most
  `150ms`. (PL-03, PL-06)
- **AC-06** (check: unit): Given the render harness, when the test walks the AC-06 example table, then: while a file is
  read, `#result` holds exactly one element with class `spinner` and `aria-hidden="true"` and a `p` with the text
  `Checking file…`; a file error (wrong type, too large, empty, missing column, unreadable) gives exactly one element
  with class `message-error` that holds an `svg` with `aria-hidden="true"` and the unchanged message as text; a file
  with no errors gives the tiles, the chips and one element with class `banner-success` that holds an `svg` with
  `aria-hidden="true"` and the text `All <n> rows are valid.`, and no `table`; a second file replaces the first result,
  and when it is chosen before the first one is read, only its result shows. `#result` keeps `aria-live="polite"` in
  `index.html`. (PL-03)
- **AC-07** (check: unit): Given the render harness and `samples/sample-invoices.csv`, when the file is chosen, then
  `#result` starts with an element of class `tiles` that holds three elements of class `tile`, in this order: classes
  `tile tile-total` (`.tile-label` `Total rows`, `.tile-value` `14`), `tile tile-valid` (`Valid rows`, `6`) and
  `tile tile-errors` (`Rows with errors`, `8`); then an element of class `rule-chips` with five elements of class
  `rule-chip`, in `InvoiceCsv.RULES` order, each with a `.rule-chip-name` and a `.rule-chip-count`: `Required field` 3,
  `Duplicate invoice number` 2, `Date format` 3, `Numeric value` 1, `Totals check` 1. A rule with 0 errors still has a
  chip with count `0`. No `ul` element and no element with class `summary` is in `#result`. (PL-04)
- **AC-08** (check: unit): Given `src/page.css`, when a test reads it, then: `.tile-value` and `.rule-chip-count` have
  colour `#1a1a1a`; `.tile-valid .tile-value` has colour `#0b5d1e` and `.tile-errors .tile-value` has colour `#b00020`;
  `.tile` and `.rule-chip` have background `#fff` and a `1px solid` border; `tbody tr:nth-child(even)` has background
  `#f6f8fb`; `th` has `position: sticky`, `top: 0` and background `#e6f0fb`; `.table-wrap` has `overflow: auto` and
  `max-height: 70vh`; and `.rule-badge` has colour `#0b4f9c`, background `#e6f0fb` and border `1px solid #0b4f9c`.
  (PL-04, PL-05)
- **AC-09** (check: unit): Given the render harness and `samples/sample-invoices.csv`, when the file is chosen, then
  `#result` holds one `.table-wrap` with one `table`; its header row has four `th` with `scope="col"` and the texts
  `Row`, `Invoice number`, `Rule`, `Message`; its `tbody` has the 10 error rows of today in the same order (rows 5 to
  14, the order of `validateCsv`); the third cell of each row holds one `span` with class `rule-badge` whose text is the
  rule name; and a row whose vendor is `<img src=x onerror=alert(1)>` gets that text as a text node only, with no `img`
  element created. (PL-05)
- **AC-10** (check: unit): Given the colour pairs of the AC-10 example table, when `PageStyleTests` reads each pair's
  text and background from `src/page.css` and computes the WCAG 2.1 contrast ratio, then every text pair is at least
  4.5:1 and the focus outline against the card background `#fff` and the page background `#f4f6f9` is at least 3:1;
  the old pairs that no longer exist (`.success` on the page) are replaced in the test by the new ones. (PL-06)
- **AC-11** (check: unit): Given `index.html`, `src/page.css` and `src/page.js`, when `SourceScanTests` runs, then all
  its existing tests pass unchanged (CSP meta tag the same, only the three relative links, no network API, no storage,
  no `innerHTML`/`outerHTML`/`insertAdjacentHTML`/`document.write`, no `@import`/`@font-face`/`url(` in CSS); and a new
  test finds no `<style` element and no `style=` attribute in `index.html`, no `setAttribute('style'` and no `.style.`
  in `src/page.js`, and no `href=` or `xlink:href=` inside any `<svg>` of `index.html` or in `src/page.js`. (PL-01,
  PL-07)
- **AC-12** (check: manual): Given the page in current Chrome, when a person does the manual check "accessibility
  check" (steps below), then the whole flow (Tab to browse, open the picker, choose the sample, read the result) works
  with the keyboard only, the result is announced through the `aria-live="polite"` region, and the Lighthouse
  accessibility audit scores 100 with no failed check on the start, errors and success states. (PL-06)
- **AC-13** (check: manual): Given current Chrome, Edge and Firefox, when a person does the manual check "style walk"
  (steps below) at 1280 px and at 360 px width, then: each state of the Screens section shows as described with no
  overlapping or cut-off text, also at 200 % zoom at 1280 px; a real file dragged over the drop zone turns it blue and
  dropping it checks it; Enter and Space on the focused browse button open the file picker; the spinner turns, and
  stands still with reduced motion on; when the table box is scrolled the header row stays visible; and at 360 px the
  page has no horizontal scroll bar while the table scrolls inside its box. (PL-01 to PL-06)

### Manual check "style walk"

In each of current Chrome, Edge and Firefox, open `index.html` from disk, at 1280 px and at 360 px width (device
toolbar): (1) look at the start state; (2) drag the sample over the drop zone, then away, then drop it on the limits
line; (3) Tab to browse and press Enter, cancel, press Space, choose the sample; (4) choose `notes.txt`, a file of 3 valid
rows and a generated 10 MB valid file, and look at the file error, success and checking states; (5) scroll the error
table box of the sample; (6) turn on reduced motion (OS setting or DevTools "Emulate CSS prefers-reduced-motion") and
choose the 10 MB file again; (7) zoom to 200 % at 1280 px.

### Manual check "accessibility check"

In current Chrome: (1) unplug or ignore the mouse, Tab to browse, press Enter, choose the sample; (2) with a screen
reader on (NVDA or VoiceOver), check that the result is read out; (3) run the Lighthouse accessibility audit on the
start state, the errors state (sample) and the success state (3 valid rows).

## Examples

### AC-01: results unchanged

| Input | Action | Today | After the change |
|---|---|---|---|
| `samples/sample-invoices.csv` | `dotnet test --nologo` | 14 / 6 / 8; 3, 2, 3, 1, 1 | the same |
| this work item's diff | `git diff --stat main` | - | no line in `src/invoice-validator.js` |

### AC-02, AC-03: page structure (start state)

| Element | Today | New |
|---|---|---|
| Page background | `#fff` | `#f4f6f9`, content in a white `.card` |
| Header | `<h1>` and privacy line on the page | `<header>` in the card: icon (inline SVG, hidden from screen readers), `<h1>` `Invoice CSV checker`, the same privacy line |
| File control | separate `Choose CSV file` button and a box `Or drop a CSV file here` | one drop zone: upload icon, `Drag your CSV here or` followed by the orange browse button `browse`, then `.csv files only, up to 10 MB` |
| `#file-input` | `accept=".csv"` | `accept=".csv"`, `aria-describedby="file-limits"` |

Edge cases for the AC-03 test: a page with a second `id="drop-area"`, a remaining `class="chooser"`, or a browse label
without `class="button"` fails.

### AC-04: drop zone (render harness and CSS)

| Starting state | Action | Today | New result |
|---|---|---|---|
| start | `dragover` on `#drop-area` | class `over`, `preventDefault` called | the same |
| class `over` | `dragleave` on `#drop-area` | class `over` removed | the same |
| class `over` | `drop` with the sample on `#drop-area` | class removed, sample result (bullet list) | class removed, sample result as in AC-07 |
| start | `drop` with no file | nothing changes | the same |
| CSS | read `.drop-area.over` | background `#e6f0fb`, border `#0b4f9c` | the same, `border-color: #0b4f9c` |
| CSS | read the browse focus rule | `3px solid #0b4f9c` | `3px solid #0b4f9c`, `outline-offset: 2px` |

### AC-05, AC-06: states (render harness)

| Starting state | Action | Today | New result |
|---|---|---|---|
| start | choose a valid `.csv`, reader not finished | `p` `Checking file…` | `.spinner` (`aria-hidden="true"`) and `p` `Checking file…` |
| start | choose `notes.txt` | `p` `Only .csv files can be checked.` | `.message-error` with hidden `svg` and the same text |
| start | choose a `.csv` of 10 485 761 bytes | `p` `The file is larger than 10 MB and was not checked.` | the same text in `.message-error` |
| start | choose an empty `.csv` | `p` with the empty-file message | the same text in `.message-error` |
| start | choose a file with header `invoice_number,vendor,date,net,total` | `p` `Missing required column(s): vat. No rows were checked.` | the same text in `.message-error` |
| start | reader fails (`onerror`) | `p` `The file could not be read.` | the same text in `.message-error` |
| start | choose a file of 3 valid rows | `ul.summary`, `p.success` `All 3 rows are valid.` | tiles 3 / 3 / 0, five chips with count `0`, `.banner-success` with hidden `svg` and `All 3 rows are valid.`, no `table` |
| errors shown (sample) | choose a file of 3 valid rows | only the new result | tiles and table of the sample gone; the 3-row success result |
| start | choose file A, then file B; B's reader finishes, then A's | only B's result | only B's result |
| CSS, reduced motion | read the `prefers-reduced-motion` block | one rule `button, .button { transition: none }` | one rule `*, *::before, *::after { animation: none !important; transition: none !important }` |

### AC-07: tiles and chips (sample file)

| Element | Today | Label or name | Number | Number colour (AC-08) |
|---|---|---|---|---|
| `.tile.tile-total` | `li` `Total rows: 14` | `Total rows` | `14` | `#1a1a1a` |
| `.tile.tile-valid` | `li` `Valid rows: 6` | `Valid rows` | `6` | `#0b5d1e` |
| `.tile.tile-errors` | `li` `Rows with errors: 8` | `Rows with errors` | `8` | `#b00020` |
| `.rule-chip` 1 to 5 | `li` `Required field: 3` … | `Required field`, `Duplicate invoice number`, `Date format`, `Numeric value`, `Totals check` | `3`, `2`, `3`, `1`, `1` | `#1a1a1a` |

Edge case: the 3-valid-rows file gives five chips, each with count `0`.

### AC-08, AC-09: error table (sample file)

| Check | Today | New |
|---|---|---|
| Header cells | `Row`, `Invoice number`, `Rule`, `Message`, `scope="col"` | the same |
| Rows and order | 10 rows, rows 5 to 14 | the same 10 rows in the same order |
| Body rows 2, 4, 6, 8, 10 | white | CSS `tbody tr:nth-child(even)` background `#f6f8fb` |
| Rule cell of each row | text node `Date format` (for example) | `span.rule-badge` with the text `Date format`; CSS text `#0b4f9c` on `#e6f0fb`, border `1px solid #0b4f9c` |
| `th` | background `#e6f0fb` | `position: sticky`, `top: 0`, background `#e6f0fb` |
| `.table-wrap` | `overflow-x: auto` | `overflow: auto`, `max-height: 70vh` |
| Vendor `<img src=x onerror=alert(1)>` and an empty `date` | text node, no `img` | the same: no `img` element in `#result` (THR-01) |

### AC-10: colour pairs (the contrast test's table)

| Element | Text | Background | Ratio | Passes |
|---|---|---|---|---|
| Browse button | `#ffffff` | `#b35900` | 4.83 | yes (4.5) |
| Browse button, hover | `#ffffff` | `#8f4700` | 6.84 | yes |
| Button, disabled | `#595959` | `#d9d9d9` | 4.96 | yes |
| Body text on page | `#1a1a1a` | `#f4f6f9` | 16.08 | yes |
| Body text, tile and chip numbers on card | `#1a1a1a` | `#ffffff` | 17.40 | yes |
| `h1` on card | `#0b4f9c` | `#ffffff` | 8.04 | yes |
| Privacy line and limits line (`.muted`) | `#4a4a4a` | `#ffffff` | 8.86 | yes |
| Drop zone while dragging | `#1a1a1a` | `#e6f0fb` | 15.10 | yes |
| Error message | `#8a1c1c` | `#fdecea` | 8.11 | yes |
| Success banner | `#0b5d1e` | `#e7f4ea` | 7.13 | yes |
| Valid rows number | `#0b5d1e` | `#ffffff` | 8.08 | yes |
| Rows with errors number | `#b00020` | `#ffffff` | 7.33 | yes |
| Table header `th` | `#1a1a1a` | `#e6f0fb` | 15.10 | yes |
| Zebra row | `#1a1a1a` | `#f6f8fb` | 16.36 | yes |
| Rule badge | `#0b4f9c` | `#e6f0fb` | 6.97 | yes |
| Focus outline on card (non-text) | `#0b4f9c` | `#ffffff` | 8.04 | yes (3) |
| Focus outline on page (non-text) | `#0b4f9c` | `#f4f6f9` | 7.42 | yes (3) |

Edge case for the test: `#767676` on `#fff` is 4.54 and passes; a lighter orange `#c25e00` with white text is 4.29 and
must fail.

### AC-11: nothing loaded, nothing blocked by the CSP

| Source contains | Result of the scan |
|---|---|
| `<svg aria-hidden="true" focusable="false" viewBox="0 0 24 24"><path d="…" fill="currentColor"/></svg>` | pass |
| `<svg style="color:red">` | fail (`style=`) |
| `<style>.x{}</style>` in `index.html` | fail |
| `<svg><use href="https://icons.example/x.svg#up"/></svg>` | fail |
| `node.setAttribute('style', 'width:1px')` or `node.style.width = '1px'` in `src/page.js` | fail |
| `@font-face { src: url(x.woff2) }` in `src/page.css` | fail (existing test) |

### AC-12: accessibility (manual "accessibility check")

| State | Action | Result |
|---|---|---|
| start | Lighthouse accessibility audit | 100, no failed check |
| errors (sample) | Lighthouse accessibility audit | 100, no failed check |
| success (3 valid rows) | Lighthouse accessibility audit | 100, no failed check |
| start | keyboard only: Tab, Enter, choose sample | result shown and read out; no mouse needed |

### AC-13: look in the browsers (manual "style walk")

| Width | Action | Result |
|---|---|---|
| 1280 px | drag the sample over the drop zone, then away | blue border and light blue background, then the normal dashed look |
| 1280 px | scroll the sample's table box down at a 600 px high window | the header row stays at the top of the box |
| 360 px | load the sample | no page scroll bar; the table scrolls inside `.table-wrap`; tiles wrap without cut-off text |
| 1280 px, reduced motion on | choose the 10 MB file | the spinner shows but does not turn |
| 1280 px, 200 % zoom | each state | no overlapping or cut-off text |

## Screens

### Invoice CSV checker
- States: start, drag-over, checking, errors, success, file error
- Shows: AC-02, AC-03, AC-04, AC-06, AC-07, AC-09, AC-12, AC-13

- **Start**: soft grey page, white card. Header: small blue document icon, `Invoice CSV checker`, the privacy line in
  muted grey. Below, the drop zone: dashed border, upload icon, `Drag your CSV here or` + orange `browse` button, and
  `.csv files only, up to 10 MB`. The result area is empty.
- **Drag-over**: the drop zone with a blue border and a light blue background.
- **Checking**: a small spinner and `Checking file…` under the drop zone.
- **Errors**: three tiles (Total rows, Valid rows green, Rows with errors red), five rule chips, then the error table
  with zebra rows, a sticky light blue header and rule badges.
- **Success**: the tiles, the chips and a green banner with a check icon and `All <n> rows are valid.`
- **File error**: one message in a light red box with a dark red left border and a warning icon.

## Non-functional requirements

- **NFR-01**: The new rendering keeps the earlier limit: the page shows the result of a generated 10 MB file in under
  5 s in current Chrome on a standard laptop (check: manual "style walk" step 4 with a generated 10 MB file with errors
  in every row). The rule badge adds one `span` per error row and no SVG per row (A-05).
- **NFR-02**: The page still works with no build step and no network, opened from disk or from a static file server, in
  current Chrome, Edge and Firefox (check: AC-11 and the manual "style walk").

## Threats

- **THR-01**: a crafted CSV puts HTML or script into a value (for example the vendor `<img src=x onerror=alert(1)>`),
  and the rewritten rendering (tiles, chips, badges, banner) sets it as HTML so it runs in the user's browser
  (Tampering, Elevation of privilege) → every value and message from the file is set with `textContent` or text nodes;
  icons are static in `index.html` or built with `document.createElementNS` from constants, never from file data
  (check: the `THR01_no_html_injection_apis` scan of AC-11 and the AC-09 harness row with that vendor).

## Edge-case scan

- `lifecycle`: n/a, nothing is stored.
- `identity`: n/a, no stored data; ids in the page (`drop-area`, `file-input`, `file-limits`, `result`) stay unique (AC-03).
- `data-volume`: NFR-01 and A-05 (a 10 MB file with many error rows still renders in under 5 s).
- `concurrency`: n/a for shared data; one user in one tab, and a second file replaces the first (AC-06).
- `outside-calls`: n/a, the page calls nothing; AC-11 keeps fonts, icons and libraries out.
- `ui-states`: AC-04, AC-05, AC-06 and the Screens section (start, drag-over, checking, errors, success, file error).
- `accessibility`: AC-04 (focus), AC-05 (reduced motion), AC-10, AC-12, A-06, A-07.
- `rate-limits`: n/a, no service.
- `observability`: n/a, a static page with no backend or logs (the earlier spec's A-13 holds).
- `compliance`: n/a for new data handling; AC-11 and THR-01 keep the file local and inert.
- `terminology`: the Terms above and A-04 (labels and messages keep today's words).

## Capability changes

### page-layout

**Added**
- **PL-01**: The page shows its content in a white card on a soft background, with a header of an inline icon, the
  title `Invoice CSV checker` and the privacy line; icons are inline SVG and fonts are the system ones.
- **PL-02**: The page has one drop zone that takes a dropped file, shows a highlighted look while a file is dragged over
  it, and holds the orange browse button for the file picker, with the limits `.csv files only, up to 10 MB` under it.
- **PL-03**: While a file is read the page shows a spinner and `Checking file…`; a file error shows in an error style
  with an icon; a file with no errors shows a green success banner with an icon.
- **PL-04**: The summary shows tiles for total rows, valid rows (green) and rows with errors (red), and one chip per
  rule with its error count, in rule order.
- **PL-05**: The error table has zebra rows, a sticky header and rule badges that show the rule name as text, and it
  scrolls inside its own box on narrow screens.
- **PL-06**: The page meets WCAG AA contrast (text 4.5:1, focus outline 3:1), works with the keyboard only and shows no
  animation or transition when the user prefers reduced motion.
- **PL-07**: A change of the page's look loads nothing from another site, keeps the Content-Security-Policy and does not
  change the checking results.

**Modified**
- none

**Removed**
- none

## AC coverage

Roadmap row: none (no roadmap exists).

## Human checkpoints

- Before planning: the requester answers Q-01 (redesign, or export, filtering and delimiter detection).
- Before QA sign-off: a person runs the manual checks "style walk" (AC-13, NFR-01, NFR-02) and "accessibility check"
  (AC-12).

## Out of scope

- Export, filtering of the error table and delimiter detection or handling (the work item's "Issue 2"; Q-01).
- D6: dark mode (`prefers-color-scheme`) and a print stylesheet (A-02).
- Changes to the validation rules, the CSV parsing, the messages or `src/invoice-validator.js`.
- External fonts, CDN icons, images loaded by URL, libraries or build tools; any change to the Content-Security-Policy.
- Sorting or paging of the error table; localisation (English only).
- An automated browser (e2e) test suite; the render harness is a unit test with a fake DOM (A-10).

## Sources

- Work item text (task message): title "Add export, filtering and delimiter detection to the Invoice CSV checker", body
  with tasks D1 to D6 and its acceptance criteria.
- `/workspace/index.html`, `/workspace/src/page.css`, `/workspace/src/page.js`, `/workspace/src/invoice-validator.js`
  (`RULES`, messages), `/workspace/README.md`.
- `/workspace/tests/App.Tests/PageStyleTests.cs`, `SourceScanTests.cs`, `SampleFileTests.cs`, `JsValidator.cs` (Jint
  4.18.2 is the test project's JavaScript engine).
- Earlier work items: `.factory9/changes/mini-mica-building-something/spec.md` (NFR-01, NFR-04, THR-01, states),
  `.factory9/changes/modernize-application/spec.md` and `plan.md` (colours, style walk, test approach).
- The spec readiness of the previous version of this spec (`/factory-work-item/spec-readiness.json`).
- `/specs`: no system spec, roadmap, glossary, decision or capability spec exists.
- WCAG 2.1 SC 1.4.3 (text 4.5:1) and SC 1.4.11 (non-text 3:1); ratios computed with the WCAG formula.

## Assumptions

- **A-02**: D6 (dark mode and print stylesheet) is not built. Why: the work item marks it optional, none of its
  acceptance criteria needs it, and D1 to D5 already fill one pull request.
- **A-03**: The colours are those of the AC-10 table: page `#f4f6f9`, card `#fff`, muted text `#4a4a4a`, error
  `#8a1c1c` on `#fdecea`, success `#0b5d1e` on `#e7f4ea`, red number `#b00020`, zebra `#f6f8fb`, badge `#0b4f9c` on
  `#e6f0fb`; the orange `#b35900`, blue `#0b4f9c` and light blue `#e6f0fb` of the earlier work item stay. Why: the work
  item keeps orange and blue and asks for WCAG AA; each pair passes 4.5:1.
- **A-04**: Tile labels keep today's words `Total rows`, `Valid rows`, `Rows with errors` (the work item writes "Total",
  "Valid", "With errors"); the success text stays the validator's `All <n> rows are valid.` (the work item writes "All
  rows valid"); the call to action becomes `browse` inside `Drag your CSV here or browse` as the work item writes. Why:
  one term per idea across the page, the README and the tests, and the messages come from the unchanged validator.
- **A-05**: A rule badge is the rule name as text in a bordered label, with no icon per row; icons appear only in the
  header, the drop zone, the error message and the success banner. Why: the work item allows "an icon or text", and an
  SVG per error row would slow a 10 MB file (NFR-01).
- **A-06**: The spinner and all icons are decorative (`aria-hidden="true"`); the status is given by the text
  `Checking file…` in the existing `aria-live="polite"` region. Why: common practice; Lighthouse needs no name on
  hidden decoration.
- **A-07**: "Phone width" is 360 px and "desktop width" is 1280 px in the "style walk". Why: common practice for the
  smallest common phone and a standard laptop.
- **A-08**: The checks stay in the project's style: unit tests in `tests/App.Tests` that read `index.html`, `src/page.css`
  and `src/page.js` as text (`PageStyleTests` updated, `SourceScanTests` extended), plus the render harness of A-10. The
  look in a real browser is checked by the manual "style walk". Why: the project has no e2e suite.
- **A-09**: The README's "Look" and "Try it with the sample" sections are updated to the new texts (`browse`, drop zone)
  and the manual checks. Why: the README names today's button text and would be wrong after the change.
- **A-10**: The render harness is a new test helper in `tests/App.Tests` that runs `src/invoice-validator.js` and
  `src/page.js` in Jint (the engine `JsValidator` already uses) with a fake `document` and `FileReader` written in
  JavaScript inside the test project. So that the fake stays small, `src/page.js` uses only these browser APIs:
  `document.getElementById`, `document.createElement`, `document.createElementNS`, `textContent`, `className`,
  `classList.add`/`remove`, `setAttribute`, `appendChild`, `addEventListener`, `preventDefault`, `FileReader` with
  `readAsText`, `onload`, `onerror`, the `files` of the input and of `dataTransfer`, and the input's `value`. The harness lets the test finish
  each fake read in any order. Why: the earlier specs left all rendering to a person; Jint is already a test dependency,
  and today's `page.js` already keeps to this list (plus `th.scope`, which becomes `setAttribute('scope', 'col')`).

## Open questions

- **Q-01** (for the requester): The title asks to "Add export, filtering and delimiter detection", but the body,
  tasks D1 to D6 and the acceptance criteria describe a visual redesign and put export, filtering and delimiter handling
  out of scope ("see Issue 2"). Should this work item build the redesign of the body, with export, filtering and
  delimiter detection in a later work item? Recommended: yes, build the redesign; the body is the only detailed request.
  This spec is written for that answer.
