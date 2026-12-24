# Plan: Invoice CSV check (mini-mica-building-something)

> **Stack note for the plan gate.** The always-on skill `foundation-web` asks for React + Vite + npm + Playwright (and a
> layer config in wave 2). This plan does not apply it. The spec rules out a build step and npm (A-01, NFR-03:
> `file://`; NFR-06: no `package.json`), it has no `e2e` criterion, and it lists e2e tests as out of scope. The project's
> environment is `dotnet`, and the spec already names `dotnet test --nologo` (A-01, AC-15), so the test command itself
> has no conflict. This is the same choice as the plans of the two earlier work items for this tool.

## Summary
The empty repository gets a static, browser-only tool:
- `index.html`, `src/page.js`, `src/page.css`;
- the logic file `src/invoice-validator.js`, a classic script (no modules) that defines one global, `InvoiceCsv`. The
  page and the tests load this same file;
- `samples/sample-invoices.csv`, copied byte for byte from `/factory-work-item/files/sample-invoices.csv`;
- a README;
- the xUnit project `tests/App.Tests` (from the scaffold). It runs the JavaScript in the Jint engine through one harness,
  so `dotnet test --nologo` runs every unit criterion;
- a separate timing project `tests/App.PerfTests` for NFR-01, outside `App.sln`.

## Approach
- **Wave 1, scaffold:** `App.sln`, `tests/App.Tests` (xUnit), `.gitignore`, made by the scaffold commands.
- **Wave 2, the risky part first (T2):** the Jint harness, the parser, the header check, the empty and header-only
  results, `checkFile`, and the fixed result shape. This shows on the first slice that Jint runs the script (BigInt
  included: checked by the planner with Jint 4.18.2, `BigInt('12100') + BigInt('-2')` gives `12098`).
- **Wave 3, four tasks in parallel, no shared files:** the per-row rules (T3); the timing project (T4); the page with
  its source scan (T5); the README (T6).
- **Wave 4 (T7):** the duplicate rule, the AC-10 summary tests, and the sample file with its exact AC-11 test.

**Contract of `InvoiceCsv`** (written once in T2; T3, T5 and T7 use it and do not change its shape):
- `RULES`: the five rule names in rule order. `REQUIRED_COLUMNS`: the six columns in AC-02 order. Every message text
  is built in this one file.
- `checkFile(name, size)` → `{ ok: true }` or `{ ok: false, message }` (AC-12).
- `parseCsv(text)` → `{ ok: true, records: [{ line, values }] }` or `{ ok: false, message }`. One pass over the text.
  It strips a leading BOM, accepts CRLF and LF, and skips blank lines. `line` is the file line where the record starts
  (A-05): a line break inside quotes moves the line counter.
- `validateCsv(text)` → `{ status: "file-error" | "empty" | "header-only" | "checked", message: string|null,
  summary: { totalRows, validRows, rowsWithErrors, perRule: { <each of the five rule names>: n } } | null,
  errors: [{ row, invoiceNumber, rule, message }] }`. For `checked`, `message` is `All <n> rows are valid.` when there
  are no errors and `null` otherwise. T2 builds the summary and the sort (row number, then rule order) from the error
  list, so the later rules only add errors.
- The row-check step is a list of per-row checks in rule order. T3 adds four of them; T7 adds the duplicate check,
  which needs one map of invoice number → row numbers built before the row loop.

**Exact totals (A-07):** each decimal string becomes a BigInt scaled to the largest number of decimals among the three
values (at least 2). The AC-08 message numbers are formatted from those same integers. No floating-point number.

**Page (AC-13):** a real `<label>` + `<input type="file" accept=".csv">` and a drop area beside it. `checkFile` runs
before `FileReader.readAsText(file, "utf-8")`. A counter of the latest file keeps only its result. Every value goes
in with `textContent`/`createElement`. Status and results sit in an `aria-live="polite"` region. The table uses `<th>`.

**Tests reuse:** `tests/App.Tests/JsValidator.cs` is the only place that makes a Jint engine (the script is parsed
once and each call returns `JSON.stringify(...)` deserialized into C# records). `tests/App.Tests/RepoPaths.cs` is the
only way tests find repository files (it walks up to `App.sln`). The timing project links both files and does not
copy them.

## New dependencies
- **Jint 4.18.2** (NuGet), in the two test projects only. Why: the environment has no Node.js, so an embedded JS
  engine is the only way `dotnet test` can run the logic file the page loads (A-01, NFR-06). Nothing ships to the page.

## Test approach
Command: `dotnet test --nologo` (all unit tests). Timing: `dotnet test tests/App.PerfTests --nologo`. That project is not
in `App.sln`, so the normal check has no wall-clock bound in it. The README names both commands.

| Criterion | Test (in `tests/App.Tests` unless named) |
|---|---|
| AC-01 | `ParsingTests`: quoted comma, doubled quote, line break in quotes (rows 2 and 4), BOM + CRLF + final CRLF, unclosed quote (T2). `RowRuleTests`: the short and the long row (T3) |
| AC-02 | `HeaderTests`: the seven header examples, including the duplicate column (A-15) |
| AC-03 | `EmptyFileTests`: the five examples |
| AC-04, AC-06, AC-07, AC-08, AC-09 | `RowRuleTests`: every example row, with the credit note |
| AC-05, AC-10 | `DuplicateAndSummaryTests`: every example |
| AC-11 | `SampleFileTests`: reads `samples/sample-invoices.csv`, asserts the summary and all 10 errors in order |
| AC-12 | `FileAcceptanceTests`: the six name and size examples |
| AC-15 | the classes above. `SampleFileTests` has a comment that maps each case AC-15 lists to its test |
| NFR-01 | `tests/App.PerfTests/ValidatorPerfTests`: 10 000 generated valid rows under 2 s, under Jint (stricter than a browser) |
| NFR-02, NFR-05, NFR-06, THR-01, THR-02 | `SourceScanTests`: scans `index.html` and `src/*.js` for network APIs, `import(`, external `src`/`href` URLs, storage APIs and HTML sinks. It also checks that there is no `package.json`, and that `index.html` loads only repository files |
| THR-03 | `FileAcceptanceTests` (size and name), `ParsingTests` (unclosed quote), `ValidatorPerfTests` (one pass) |
| AC-13, AC-14, AC-16, NFR-03, NFR-04, and the manual parts of NFR-01, THR-01 | manual: page walk, local only, accessibility check, README walk |

## Risks and assumptions
- Jint may behave differently from the browser engines. T2 runs the script under Jint first, and the manual page walk
  covers Chrome, Edge and Firefox. If something Jint lacks shows up, the script keeps to plain ES2020.
- The NFR-01 bound is measured under Jint, which is slower than browsers. A miss shows in the timing run and review.
- Open work items: `workitem-sa-standard-mini` changes the same files, but it failed, so it does not build and this
  plan does not wait for it. `novi-test-item` is not in the list of open work items. If either one is later revived
  and merged, it conflicts with these files (A-14).
- Assumption: the build image has the .NET 8 SDK (8.0.428 here) and NuGet access.

## Patterns used
There is no `docs/architecture.md` and no Patterns table yet. New patterns:
- **One plain-script logic file with one global (`InvoiceCsv`)**, used by the page and the tests. Why: it works from
  `file://` with no build (NFR-03).
- **The Jint harness `tests/App.Tests/JsValidator.cs`**, the only way tests call the JavaScript.
- **`tests/App.Tests/RepoPaths.cs`**, the only way tests find repository files.

## Risk
Low: a new, browser-only tool in an empty repository. Nothing is stored or sent, and no existing code or data is
touched. If the tool is wrong, a finance user sees wrong or missing validation errors. Their file is never changed.

## How to undo
Revert the pull request. There are no migrations, no stored data and no deployment to roll back.
