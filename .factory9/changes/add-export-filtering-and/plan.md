# Plan: Redesign the Invoice CSV checker page (add-export-filtering-and)

> **Stack note for the plan gate.** The always-on skill `foundation-web` asks for React + Vite + npm + Playwright.
> This plan does not apply it, the same as the plans of `mini-mica-building-something` and `modernize-application`:
> the page is a static, build-free page opened from disk (NFR-02), the spec has no `e2e` criterion and puts an e2e
> suite out of scope (A-08, A-10). The project's environment is `dotnet`; `dotnet test --nologo` runs every test this
> plan adds. Q-01 is settled: this work item builds the redesign (D1 to D5); export, filtering and delimiter detection
> are a later work item.

## Summary
A visual and usability redesign of `index.html`, `src/page.css` and `src/page.js`: card layout with a header, one drop
zone, spinner / error / success states, summary tiles and rule chips, and a zebra error table with sticky header and
rule badges. `src/invoice-validator.js` is not touched (AC-01). First a render harness (A-10) runs `src/page.js` in
Jint against a small fake DOM, so the rendering of each step is unit-tested. Built in the spec's order. The steps share `page.css`, `page.js` and the two
page test files, so each step is its own wave. Only the layout runs beside the harness, and the scan and README run beside the table.

## Approach
Seven tasks in five waves. Two changes since the last plan, both from plan_score (task size). The old T1 is now two tasks: the harness with a smoke test, then the criterion tests. The old T3 is now two tasks: states, then tiles and chips.
- **Wave 1, in parallel (the files do not overlap).**
  - T1 **render harness**, the risky part, so it comes first. `tests/App.Tests/JsValidator.cs` stays "the only place that makes a Jint engine". It gets `public static Engine NewEngine()`, which its own `Call` uses too. `tests/App.Tests/FakeDom.js` holds the fake `document` and elements: `classList`, `setAttribute`, `appendChild` returns the child, the `textContent` setter replaces the children with one text node and never parses HTML, plus `createElementNS` and events with `preventDefault`. It also holds a fake `FileReader` whose reads the test finishes or fails in any order. The file is read via `RepoPaths`. `PageHarness.cs` gives tests a node tree. `PageHarnessTests.cs` has only two smoke tests of the harness.
  - T2 **layout and drop zone**: `index.html`, `page.css` and `PageStyleTests.cs`. `page.js` only reads `#file-input`, `#drop-area` and `#result`, which stay, so T2 does not need the harness. `/factory-work-item/mockup.html` is the look reference. Its inline `<style>` is not copied (CSP, AC-11).
- **Wave 2**, T3: the criterion tests on today's page (`PageRenderTests.cs`): drag and drop, the late reader, the vendor text. Plus the `th.setAttribute('scope','col')` change (A-10).
- **Wave 3**, T4 **states**:
  - an `icon()` helper that uses `createElementNS` with constant path data;
  - `.spinner` with `Checking file…`, `.message-error` and `.banner-success`;
  - the reduced-motion block becomes the one `*, *::before, *::after` rule;
  - the existing at-rule splitting in `PageStyleTests` learns `@keyframes`. There is no second parser.
- **Wave 4**, T5 **tiles and chips** in `InvoiceCsv.RULES` order. They replace the summary list.
- **Wave 5, in parallel.**
  - T6 **error table and contrast**: a `span.rule-badge` per row (no SVG per row, A-05), zebra rows, a sticky `th`, and `.table-wrap { overflow: auto; max-height: 70vh }`. The contrast theory is rewritten to the AC-10 table.
  - T7 **source scan and README**: the AC-11 scan, with one helper proved on the spec's example inputs. The README covers "Try it with the sample", "Look" and the manual checks.
- What the tasks reuse:
  - in `page.js`: the `el` and `show` helpers and the `latest` guard;
  - in `PageStyleTests.cs`: the CSS reader and the WCAG formula;
  - `RepoPaths`, and the `JsValidator` engine.
- The steps share `page.js`, `page.css`, `PageStyleTests.cs` and `PageRenderTests.cs`, so T3 to T6 run one after another.

## New dependencies
None. Jint 4.18.2 is already in `tests/App.Tests`.

## Test approach
Command: `dotnet test --nologo`. New test files: `tests/App.Tests/PageHarnessTests.cs` (the harness's own smoke tests, T1) and `tests/App.Tests/PageRenderTests.cs` (the criterion tests).
- **AC-01**: the existing result tests stay unchanged and pass: `SampleFileTests`, `RowRuleTests` and `DuplicateAndSummaryTests`. No task lists `src/invoice-validator.js`.
- **AC-02**: `PageStyleTests.AC02_card_and_header` (T2).
- **AC-03**: `PageStyleTests.AC03_one_drop_zone` (T2). Its check fails on the spec's edge cases: a second `drop-area`, a `chooser`, a label without `button`.
- **AC-04**:
  - CSS: `PageStyleTests.AC04_drop_zone_and_focus_rules` (T2).
  - harness: `PageRenderTests.AC04_drag_over_leave_drop` (T3; T5 tightens it to the AC-07 tiles) and `AC04_drop_without_file_changes_nothing` (T3).
- **AC-05**: `PageStyleTests.AC05_states_and_reduced_motion` (T4). It replaces `AC07_reduced_motion`, whose rule the spec replaces.
- **AC-06**:
  - `AC06_late_reader_is_ignored` (T3);
  - `AC06_states`, a theory over the AC-06 example rows, plus `AC06_second_file_replaces_first` and `AC06_aria_live_kept` (T4);
  - T5 adds tiles 3/3/0 to the valid row of `AC06_states`.
- **AC-07**: `PageRenderTests.AC07_tiles_and_chips_for_sample` and `AC07_zero_chips_for_valid_file` (T5).
- **AC-08**: `PageStyleTests.AC08_tile_and_chip_colours` (T5) and `AC08_table_colours` (T6).
- **AC-09**: `PageRenderTests.AC09_error_table_for_sample` (T6).
- **AC-10**: `PageStyleTests.AC10_colour_pairs_reach_contrast`, a theory over the AC-10 table. It also checks the focus outline on `#fff` and `#f4f6f9`, keeps `AC03_ratio_formula` and adds `#767676`/`#fff` = 4.54 (T6).
- **AC-11**: `SourceScanTests.AC11_no_inline_style_or_svg_links` and `AC11_scan_catches_examples` (T7). The existing scans stay unchanged.
- **THR-01**: `PageRenderTests.THR01_vendor_html_stays_text` (T3, kept green through T6) and the existing `SourceScanTests.THR01_no_html_injection_apis`.
- **AC-12, AC-13, NFR-01, NFR-02**: manual. They are the "accessibility check" and the "style walk", named in the README by T7, and they stay with QA. The design part of NFR-01 (one `span` per row, no SVG) is held in T6.

## Risks and assumptions
- Jint with a hand-written fake DOM: a gap in the fake (e.g. `appendChild` return value, `textContent = ''`) shows in
  T1, before any redesign work.
- The fake DOM never parses HTML, so THR-01 relies on the source scan (no HTML APIs) plus the text-equality check.
- The reduced-motion rule needs `!important` to beat the spinner's animation (AC-05).
- The CSS reader of `PageStyleTests` handles one at-rule block by name; `@keyframes spin` must be split out the same
  way as the reduced-motion block (T3 extends the existing helper, no second parser).

## Risk
Low: only the look and the rendering of the page change; the checking logic is untouched and its tests still run.
When wrong, a state could look off or be harder to read, or a result could be shown incompletely; the harness tests
cover every state and the sample numbers.

## How to undo
Revert the pull request. No data, migration or configuration is involved.

## Patterns used
- No `docs/architecture.md` exists. Existing patterns: files found through `RepoPaths`
  (`tests/App.Tests/RepoPaths.cs`); one Jint engine factory in `tests/App.Tests/JsValidator.cs`; CSS read as text with
  the reader and WCAG formula of `tests/App.Tests/PageStyleTests.cs`; source scans as in
  `tests/App.Tests/SourceScanTests.cs`; DOM built with the `el` helper and `textContent` in `src/page.js`.
- New: the render harness (fake DOM in JS, `PageHarness.cs`), because the spec moves rendering checks from manual to
  unit (A-10).
