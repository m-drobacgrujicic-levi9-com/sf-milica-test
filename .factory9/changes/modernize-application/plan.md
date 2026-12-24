# Plan: Modernize the application: styled buttons in orange and blue (modernize-application)

> **Stack note for the plan gate.** The always-on skill `foundation-web` asks for React + Vite + npm + Playwright and
> tokens in `src/styles/tokens.css`. This plan does not apply it, the same as the plan of the earlier work item
> (`mini-mica-building-something`). The page is a static, build-free page opened from disk (NFR-02), the spec changes
> styles only, it has no `e2e` criterion, and it names unit tests in `tests/App.Tests` (A-05). The project's
> environment is `dotnet`, and `dotnet test --nologo` runs every test this plan adds.

## Summary
A restyle only. `src/page.css` gets one shared button rule (`button, .button`), hover, focus and disabled rules, a
reduced-motion block, a blue `h1`, a blue focus outline and light blue table headers, with the colours of A-01. A new
xUnit test file reads `src/page.css` and `index.html` as text and checks AC-01, AC-02, AC-03 and AC-07; the existing
source scan gets the CSS checks of AC-05. `index.html`, `src/page.js` and `src/invoice-validator.js` do not change
(the label already has class `button`; A-06). One behaviour, so one task in one wave.

## Approach
- **`src/page.css`** (A-01 to A-04):
  - `button, .button { display:inline-block; padding:0.6rem 1.2rem; min-height:2.75rem; border:0; border-radius:0.5rem;
    font:inherit; font-weight:600; background:#b35900; color:#fff; cursor:pointer; transition:background-color 150ms; }`
    (replaces today's `.button` rule).
  - `button:hover, .button:hover { background:#8f4700; color:#fff; }`
  - Focus: `button:focus-visible, input[type="file"]:focus-visible + .button { outline:3px solid #0b4f9c;
    outline-offset:2px; }`; the global `:focus-visible` outline also turns `#0b4f9c`.
  - Disabled, written **after** the hover rule so it wins on hover too (`button:disabled` and `button:hover` have the
    same specificity): `button:disabled, .button[aria-disabled="true"], input[type="file"]:disabled + .button
    { background:#d9d9d9; color:#595959; cursor:not-allowed; }`.
  - `@media (prefers-reduced-motion: reduce) { button, .button { transition: none; } }`.
  - `h1 { color:#0b4f9c; }`, `th { background:#e6f0fb; }` (today `#eee`); `.drop-area.over` stays `#e6f0fb` /
    `#0b4f9c`; body and `.success` colours stay.
  - No `@import`, `@font-face` or `url(` (AC-05); the 360 px / 200 % zoom fit stays with `display:inline-block` and the
    flex-wrapping `.chooser` (AC-04, manual).
- **Tests reuse** `tests/App.Tests/RepoPaths.cs` to find files (no second path helper) and the xUnit style of
  `SourceScanTests.cs`. The new test file holds one small private CSS reader (rules split on `}` into selector list and
  declarations, comments stripped; the `@media` block read by its name) and the WCAG 2.1 relative-luminance ratio. No
  CSS library, no new package.

## Test approach
Command: `dotnet test --nologo` (runs `tests/App.Tests`).
- **AC-01** `PageStyleTests.AC01_shared_button_rule`: finds the rule whose selector list has both `button` and
  `.button` and asserts `border-radius:0.5rem`, `padding:0.6rem 1.2rem`, `min-height:2.75rem`, `font-weight:600`,
  `border:0|none`, `cursor:pointer`; and every `<button` or `class="… button …"` element in `index.html` is a
  `<button>` or carries class `button`.
- **AC-02** `PageStyleTests.AC02_hover_focus_disabled_rules`: the three rules with the selectors the AC names, the
  `3px` outline in `#0b4f9c`, `cursor:not-allowed`, and the A-01 colours (hover `#8f4700`/`#fff`, disabled
  `#d9d9d9`/`#595959`); the disabled rule comes after the hover rule in the file.
- **AC-03** `PageStyleTests.AC03_colour_pairs_reach_contrast` (theory over the pairs of the spec's AC-03 table, each
  colour read from its rule in `page.css`: `.button`, `.button:hover`, `button:disabled`, `h1` on `body`
  background, `body`, `th` on `th` background with `body` text, `.drop-area.over`, `.success`; focus outline ≥ 3:1),
  plus `AC03_ratio_formula` with the examples: `#ffffff`/`#b35900` = 4.83, `#ffffff`/`#c25e00` = 4.29 (below 4.5,
  must fail the check).
- **AC-05** in `SourceScanTests`: `AC05_csp_meta_tag_unchanged` (the exact content string of today's tag);
  `AC05_css_loads_nothing` (`page.css` has no `@import`, `@font-face`, `url(`); the existing
  `NFR06_script_and_stylesheet_paths_are_relative_existing_files` keeps the three-link check.
- **AC-06**: the existing `SampleFileTests` (14 / 6 / 8; 3, 2, 3, 1, 1) stay unchanged and must pass. "Not changed"
  of `src/invoice-validator.js` and `src/page.js` is held by the task's file list; the reviewer checks the diff has no
  line in them.
- **AC-07** `PageStyleTests.AC07_reduced_motion`: the `@media (prefers-reduced-motion: reduce)` block sets
  `transition: none` for `button` and `.button`; any `transition` outside it is at most `150ms`.
- **AC-04, NFR-01, NFR-02**: manual ("style walk", "accessibility check"); they stay with QA. The README gets one
  line that names the colours and the manual checks.

## Risks and assumptions
- Orange `#b35900` with white is 4.83:1, near the limit; AC-03's test pins it.
- The CSS reader in the test is deliberately simple (no nesting beyond the one `@media` block); a later CSS change
  with nested at-rules may need it extended.

## Patterns used
- No `docs/architecture.md` exists. Existing patterns: tests read repository files through `RepoPaths`
  (`tests/App.Tests/RepoPaths.cs`); text scans of sources as in `tests/App.Tests/SourceScanTests.cs`.

## Risk
Low: only styles change. When wrong, the button or a text could look off or be harder to read; the check results
cannot change (the logic and page script are untouched and their tests still run).

## How to undo
Revert the pull request. No data, migration or configuration is involved.
