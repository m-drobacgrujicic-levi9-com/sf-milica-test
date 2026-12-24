# Spec: Modernize the application: styled buttons in orange and blue

## Summary

The invoice CSV check page (`index.html`, `src/page.css`) works but looks plain. The requester (GitHub issue
`sf-milica-test#2`) wants a modern, branded look: styled buttons and an orange and blue colour scheme. This work item
changes only the styles: the page's one button ("Choose CSV file", a `<label class="button">` for the hidden file input)
and any future `<button>` get rounded corners, padding and visible hover, keyboard focus and disabled states. Headings
and accents use blue; the call to action uses orange. Every text and background pair keeps a contrast ratio of at least
4.5:1. The checking logic, the page script, the messages and the results do not change.

- Decisions needed: none open. The exact colours and sizes are defaults (A-01 to A-06).
- Risks: orange with white text is close to the 4.5:1 limit (the chosen `#b35900` gives 4.83:1; lighter oranges fail),
  so the colours are fixed in A-01 and checked by a unit test (AC-03).
- Dependencies: none. No other work item, system, data or person is needed besides the "style walk" manual check.
- Impact on data, security and privacy: none. No stored data, no new input, no network call; the Content-Security-Policy
  of `index.html` stays as it is and the page still loads nothing from another site (AC-05).
- Size: one small pull request (`src/page.css`, possibly a class in `index.html`, one new test file, a README line).
- No system spec, roadmap or capability spec exists (`/specs/.factory9` holds only earlier changes), so this work item
  starts the capability `page-appearance`.

## User stories

- **US-1 (P1)**: As a finance user, I want the page to look modern and in the company's orange and blue, so that it
  feels like a maintained, branded tool.
- **US-2 (P1)**: As a keyboard or low-vision user, I want buttons with clear hover, focus and disabled states and
  readable contrast, so that I can still use the page after the restyle.
- **US-3 (P1)**: As a finance user, I want the check results to stay exactly the same, so that the restyle does not
  change what goes to accounting.

## Terms

- **button**: an element of the page that a person activates: a `<button>` element or an element with class `button`
  (today only the label "Choose CSV file").
- **call to action**: the "Choose CSV file" button, the one action the page asks for.
- **colour pair**: a text colour and the background colour it is shown on.

## Acceptance criteria

- **AC-01** (check: unit): Given `src/page.css`, when a test reads it, then one rule whose selector list contains both
  `button` and `.button` sets a border radius of `0.5rem`, padding `0.6rem 1.2rem`, a `min-height` of `2.75rem`,
  `font-weight: 600`, no visible border (`border: 0` or `none`) and `cursor: pointer`; and every element of `index.html`
  that is a `<button>` or has class `button` is covered by that selector. (PA-01)
- **AC-02** (check: unit): Given `src/page.css`, when a test reads it, then it has a hover rule
  (`.button:hover` and `button:hover`), a keyboard focus rule (`input[type="file"]:focus-visible + .button` and
  `button:focus-visible`) with a `3px` outline, and a disabled rule (`button:disabled`, `.button[aria-disabled="true"]`
  and `input[type="file"]:disabled + .button`) with `cursor: not-allowed`, each with the colours of A-01. (PA-02)
- **AC-03** (check: unit): Given the colour pairs of A-01, when a test reads each pair's text and background colour
  from `src/page.css` and computes the WCAG 2.1 contrast ratio, then every pair is at least 4.5:1, and the focus
  outline against the white page background is at least 3:1. (PA-03)
- **AC-04** (check: manual): Given the page open in current Chrome, Edge and Firefox, when a person does the manual
  check "style walk" (below), then the button is orange with rounded corners in the start state, turns darker orange on
  mouse hover, shows a blue 3px outline when reached with Tab, looks grey and shows the not-allowed cursor when the file
  input gets the `disabled` attribute in the developer tools, and the `h1` heading is blue. (PA-01, PA-02, PA-04)
- **AC-05** (check: unit): Given `index.html` and `src/page.css`, when the source scan runs, then the
  Content-Security-Policy meta tag is unchanged, `index.html` still links only `src/page.css`, `src/invoice-validator.js`
  and `src/page.js`, and `src/page.css` contains no `@import`, no `@font-face` and no `url(`. (PA-05)
- **AC-06** (check: unit): Given `samples/sample-invoices.csv`, when the existing tests run with `dotnet test --nologo`,
  then all of them pass, and the sample still gives 14 total rows, 6 valid, 8 with errors (Required field 3, Duplicate
  invoice number 2, Date format 3, Numeric value 1, Totals check 1); `src/invoice-validator.js` and `src/page.js` are
  not changed by this work item. (PA-06)
- **AC-07** (check: unit): Given `src/page.css`, when a test reads it, then a `@media (prefers-reduced-motion: reduce)`
  block sets `transition: none` for `button` and `.button` (the colour change on hover may fade in at most `150ms`
  otherwise). (PA-04)

### Manual check "style walk"

In each of current Chrome, Edge and Firefox, open `index.html` from disk: (1) look at the start state; (2) move the mouse
over "Choose CSV file"; (3) press Tab until the button has focus; (4) in the developer tools add `disabled` to
`#file-input` and look at the button, then remove it; (5) choose `samples/sample-invoices.csv` and look at the summary,
the error table and the drop area while dragging a file over it; (6) zoom to 200 % and check nothing overlaps.

## Examples

### AC-01, AC-02, AC-04: button look and states

| Starting state | Action | Today | New result |
|---|---|---|---|
| Start state | Look at "Choose CSV file" | blue `#0b4f9c`, white text, radius 4px | orange `#b35900`, white text, radius `0.5rem`, padding `0.6rem 1.2rem`, bold 600 |
| Start state | Mouse over the button | no change | background `#8f4700`, text white |
| Start state | Tab to the button | orange `#b35900` 3px outline | blue `#0b4f9c` 3px outline, offset 2px |
| `disabled` set on `#file-input` | Look at the button | blue, pointer cursor | background `#d9d9d9`, text `#595959`, not-allowed cursor, no hover change |
| `disabled` set on `#file-input` | Mouse over the button | - | stays `#d9d9d9` / `#595959` |
| Page at 200 % zoom or 360 px wide | Look at the button | fits | fits, text on one or more lines, no overlap with the drop area |

### AC-03: colour pairs (the contrast test's table)

| Element | Text | Background | Ratio | Passes 4.5:1 |
|---|---|---|---|---|
| Button | `#ffffff` | `#b35900` | 4.83 | yes |
| Button, hover | `#ffffff` | `#8f4700` | 6.84 | yes |
| Button, disabled | `#595959` | `#d9d9d9` | 4.96 | yes |
| `h1` heading | `#0b4f9c` | `#ffffff` | 8.04 | yes |
| Body text | `#1a1a1a` | `#ffffff` | 17.40 | yes |
| Table header `th` | `#1a1a1a` | `#e6f0fb` | 15.10 | yes |
| Drop area while dragging | `#1a1a1a` | `#e6f0fb` | 15.10 | yes |
| Success message | `#0b5d1e` | `#ffffff` | 8.08 | yes |
| Focus outline (non-text, 3:1) | `#0b4f9c` | `#ffffff` | 8.04 | yes |

Edge case for the test: a lighter orange such as `#c25e00` with white text gives 4.29 and must fail the test.

### AC-05: nothing from another site

| `src/page.css` contains | Result of the scan |
|---|---|
| only colours, sizes and selectors | pass |
| `@import url("https://fonts.example/x.css")` | fail |
| `@font-face { src: url(font.woff2) }` | fail |
| `background: url(img.png)` | fail |

### AC-06: results unchanged

| Input | Action | Today | After the change |
|---|---|---|---|
| `samples/sample-invoices.csv` | `dotnet test --nologo` (`SampleFileTests`) | 14 / 6 / 8; 3, 2, 3, 1, 1 | the same |
| any change | `git diff --stat` on the base branch | - | no line in `src/invoice-validator.js` or `src/page.js` |

### AC-07: reduced motion

| Browser setting | Action | Result |
|---|---|---|
| no motion preference | mouse over the button | colour changes, fade of at most 150 ms |
| `prefers-reduced-motion: reduce` | mouse over the button | colour changes at once, no fade |

## Screens

### Invoice CSV check page
- States: start, hover, keyboard focus, disabled, drag-over, checking, errors, success, file error
- Shows: AC-01, AC-02, AC-03, AC-04, AC-07

## Non-functional requirements

- **NFR-01**: The page keeps NFR-04 of the earlier work item: keyboard only use works, and the browser's Lighthouse
  accessibility audit scores 100 with no failed check on the start and errors states after the restyle (check: manual
  "accessibility check" in Chrome).
- **NFR-02**: The page works with no build step and no network, opened from disk in current Chrome, Edge and Firefox
  (check: manual "style walk" and AC-05).

## Edge-case scan

- `lifecycle`: n/a, nothing is stored.
- `identity`: n/a, no stored data and no ids change.
- `data-volume`: n/a, the logic and the result rendering do not change (AC-06).
- `concurrency`: n/a, one user in one tab, styles only.
- `outside-calls`: n/a, the page calls nothing; AC-05 keeps fonts and libraries out.
- `ui-states`: covered by AC-02, AC-04 and the Screens section (hover, focus, disabled; the result states keep their texts).
- `accessibility`: covered by AC-03, AC-07, NFR-01, A-04.
- `rate-limits`: n/a, no service.
- `observability`: n/a, a static page with no backend or logs.
- `compliance`: n/a, no personal data handled differently.
- `terminology`: covered by the Terms section and A-06 (the button keeps its text "Choose CSV file").

## Capability changes

### page-appearance

**Added**
- **PA-01**: Every button of the page (a `<button>` or an element with class `button`) has one shared style: rounded
  corners (`0.5rem`), padding `0.6rem 1.2rem`, a height of at least `2.75rem`, bold text (600) and no border.
- **PA-02**: Buttons show a darker background on hover, a 3px blue outline on keyboard focus, and a grey,
  not-allowed look when disabled.
- **PA-03**: The page uses an orange and blue scheme: the call to action is orange, headings, focus and accents are
  blue; every text and background pair has a contrast ratio of at least 4.5:1, and focus outlines at least 3:1.
- **PA-04**: Colour changes on hover fade in at most 150 ms, and not at all when the user prefers reduced motion.
- **PA-05**: The page's styles load nothing from another site: no web font, icon set, CSS library or image URL.
- **PA-06**: A change of the page's look does not change the checking results.

**Modified**
- none

**Removed**
- none

## AC coverage

Roadmap row: none (no roadmap exists).

## Human checkpoints

- Before QA sign-off, a person runs the manual checks "style walk" (AC-04, NFR-02) and "accessibility check" (NFR-01).
- At the spec gate, the requester accepts the colours of A-01 (orange call to action, blue headings and focus).

## Out of scope

- Changes to the validation rules, the CSV parsing, the messages or `src/page.js`.
- New features, new pages, a new layout, a dark theme, a logo.
- Disabling the button in any situation: no behaviour disables it today; this work item only gives the disabled state
  its style.
- Loading anything from another site (fonts, icon sets, CSS libraries).
- Creating the capability spec `invoice-csv-validation` of the earlier work item.

## Sources

- Work item text "SF1 - I want to modernize application" (GitHub issue `m-drobacgrujicic-levi9-com/sf-milica-test#2`, task message).
- `/workspace/index.html`, `/workspace/src/page.css`, `/workspace/src/page.js`, `/workspace/README.md`.
- `/workspace/tests/App.Tests/SourceScanTests.cs`, `/workspace/tests/App.Tests/SampleFileTests.cs`.
- Earlier work item spec `.factory9/changes/mini-mica-building-something/spec.md` (NFR-04, capability ids).
- `/specs`: no system spec, roadmap, glossary, decision or capability spec exists.
- WCAG 2.1 contrast formula (SC 1.4.3 text 4.5:1, SC 1.4.11 non-text 3:1); ratios computed with that formula.

## Assumptions

- **A-01**: The colours are: call to action `#b35900` (hover `#8f4700`) with white text; blue `#0b4f9c` for the `h1`
  heading, the focus outline and the drag-over border; light blue `#e6f0fb` for table headers and the drag-over
  background; disabled `#d9d9d9` with `#595959` text; body text `#1a1a1a` on white. Why: the work item suggests blue for
  headings and orange for the call to action; `#0b4f9c` and `#b35900` are already the page's colours, and they pass 4.5:1.
- **A-02**: The "Choose CSV file" button is the call to action and is orange; there is no other button today, so no
  button is blue. Why: the work item names orange for "the call to action", and the page has one action.
- **A-03**: Corner radius `0.5rem`, padding `0.6rem 1.2rem`, minimum height `2.75rem` (44 px), weight 600. Why: common
  practice for touch-friendly buttons; WCAG 2.5.8 asks for at least 24 px.
- **A-04**: The focus outline turns blue `#0b4f9c` (today orange) so it stays visible next to the orange button. Why:
  an orange outline around an orange button is hard to see.
- **A-05**: The style is checked by unit tests that read `src/page.css` as text (in `tests/App.Tests`, the project's
  xUnit style); there is no e2e suite and this work item adds none. Why: the project's existing test style.
- **A-06**: The button text, the page texts and the page structure stay as they are; only `class` attributes in
  `index.html` may change. Why: the work item excludes a new layout.

## Open questions

none
