# Spec: End-to-end browser tests for the Invoice CSV checker (e2e-tests-for-application)

## Summary

The Invoice CSV checker (`index.html`, `src/page.js`, `src/page.css`, `src/invoice-validator.js`) is tested today
only inside the .NET process: `tests/App.Tests` runs the scripts in the Jint engine against a fake DOM
(`FakeDom.js`, `PageHarness.cs`). No test opens the real page in a real browser. So a broken script path, a
Content-Security-Policy that blocks the page's own scripts, a real drag and drop, the keyboard path to the file
picker, the sticky table header or the 360 px layout can break, and the unit tests still pass. Today a person finds
these only through the manual "style walk" before a release. This work item adds an automated end-to-end (e2e)
suite. It drives the real page in headless Chromium through every user flow: start, choose, drop, each file error,
success, errors, a second file, keyboard, narrow screen, reduced motion, a 10 MB file, a crafted CSV, and the page
opened from disk. The page and the checking logic do not change.

- **Decisions needed**: none open. The defaults are A-01 to A-11 (tool: Playwright for .NET with xUnit; Chromium
  only; a separate test project outside `App.sln`, run with its own command, the same as `tests/App.PerfTests`).
- **Dependencies**: the NuGet package `Microsoft.Playwright` and a one-time Chromium download from the Playwright
  download site (A-03). The machine that runs the suite needs network access once for this download (human
  checkpoint HC-01). No other work item, service, data or person is needed. The other client projects are not touched.
- **Impact on data, security and privacy**: no stored data, no personal data (all test files are generated with
  made-up values, or are the existing sample file; A-09). The suite starts a small static file server on
  `127.0.0.1` only (THR-01) and adds one test dependency (THR-02). The page itself does not change.
- **Risks**: (1) the page opened from disk (`file://`) has the CSP `script-src 'self'`. The README says this works,
  but no test has proved it. If AC-12 fails, it is a real defect of the page, and the fix is a follow-up work item,
  not a change to the test. (2) The 10 MB timing (NFR-01) runs on the test machine, which can be slower than a laptop.
- **Capabilities**: no change. The suite proves what `page-layout` (PL-01 to PL-07) already requires; no behaviour a
  person sees changes. No system spec, roadmap, glossary or decision exists in `/specs`.
- **Size**: one pull request: one new test project (`tests/App.E2ETests`), its static server, about 15 tests, and a
  README section.

## User stories

- **US-1 (P1)**: As the owner of the checker, I want every user flow tested in a real browser on each change, so that
  a broken page is caught before a release and not by a finance user.
- **US-2 (P1)**: As a developer, I want one command that installs the browser and one that runs the suite, with a
  screenshot and a trace when a test fails, so that I can see why it failed.
- **US-3 (P2)**: As the person who does the release checks, I want the parts of the manual "style walk" that a machine
  can check (drag over, keyboard, sticky header, 360 px, reduced motion, 10 MB) automated, so that only the human
  checks stay manual.

## Acceptance criteria

Terms (the same words as the earlier work items, the page and the README):
- **e2e suite**: the new xUnit project `tests/App.E2ETests` that drives the page in headless Chromium with Playwright.
- **page server**: the static file server that the e2e suite starts on `127.0.0.1` on a free port; it serves the
  repository files the page needs.
- **drop zone**, **browse button**, **tile**, **rule chip**, **rule badge**: as in `page-layout` and the earlier
  spec: `#drop-area`, the label `browse`, `.tile`, `.rule-chip`, `.rule-badge`.
- **sample**: `samples/sample-invoices.csv` (14 rows; 14 / 6 / 8; per rule 3, 2, 3, 1, 1).
- **3-valid file**: a generated CSV with the header `invoice_number,vendor,date,net,vat,total` and three valid rows,
  for example `INV-1,Vendor A,2024-01-15,100.00,21.00,121.00`, `INV-2,…`, `INV-3,…`.
- **held read**: a test-only init script (A-06) that makes `FileReader.readAsText` wait until the test releases it, so
  the test can see the checking state. Without it, every read runs as in a normal browser.
- **page error**: an uncaught script error on the page (Playwright `pageerror`) or a CSP violation
  (`securitypolicyviolation` event).
- Every expected text is the exact text of `src/page.js`, `index.html` or `src/invoice-validator.js` today.

- **AC-01** (check: e2e): Given a machine with the .NET 8 SDK where Chromium was installed once with the command in
  the README, when `dotnet test tests/App.E2ETests --nologo` runs in the repository root, then the e2e suite starts the
  page server, runs every test in headless Chromium and passes. `dotnet test --nologo` in the root still runs only
  `tests/App.Tests`, because `App.sln` does not list the new project. When Chromium is not installed, the run fails
  and its output names the install command.
- **AC-02** (check: e2e): Given the page server, when a test opens `/index.html`, then the title is
  `Invoice CSV checker`; the `h1` is `Invoice CSV checker`; the privacy line
  `The file stays on this computer. It is checked in your browser and is never sent anywhere.` is visible; the drop
  zone shows `Drag your CSV here or`, the browse button `browse` and `.csv files only, up to 10 MB`; `#result` is
  empty and has `aria-live="polite"`; the page loads exactly `index.html`, `src/page.css`,
  `src/invoice-validator.js` and `src/page.js` from the page server, each with status 200, and nothing else apart from
  an optional `/favicon.ico`; and there is no page error. (PL-01, PL-02, PL-07)
- **AC-03** (check: e2e): Given the start state, when the test clicks the browse button, takes the file chooser and
  chooses the sample, then `#result` shows the tiles `Total rows` 14, `Valid rows` 6, `Rows with errors` 8; five rule
  chips in rule order with the counts 3, 2, 3, 1, 1; and one table with the header cells `Row`, `Invoice number`,
  `Rule`, `Message` and the 10 body rows of the AC-03 example table, in that order, with the rule of each row inside a
  `.rule-badge`. There is no page error. (PL-04, PL-05)
- **AC-04** (check: e2e): Given the start state, when the test sends `dragenter` and `dragover` with a `DataTransfer`
  that holds the sample to the drop zone, then the drop zone has the class `over` and its computed background is
  `rgb(230, 240, 251)`; after `dragleave` the class is gone; after `dragover` and then `drop` of the sample, the class
  is gone and `#result` shows the AC-03 result (14 / 6 / 8). (PL-02)
- **AC-05** (check: e2e): Given the start state, when the test chooses each file of the AC-05 example table through
  the browse button, then `#result` holds exactly one `.message-error` with an `svg` and the exact message of that
  row, and no tile, no chip and no table. (PL-03)
- **AC-06** (check: e2e): Given the start state, when the test chooses the 3-valid file, then `#result` shows the
  tiles 3 / 3 / 0, five rule chips each with the count `0`, one `.banner-success` with the text
  `All 3 rows are valid.`, and no table. (PL-03, PL-04)
- **AC-07** (check: e2e): Given the sample result on the page, when the test chooses the 3-valid file, then only the
  3-valid result of AC-06 shows (no table, no tile with 14); and when it then chooses `notes.txt`, only the
  `.message-error` `Only .csv files can be checked.` shows. When the test chooses the same sample twice in a row, the
  second choice shows the AC-03 result again. (PL-03)
- **AC-08** (check: e2e): Given the held read, when the test chooses the sample, then before the release `#result`
  holds one `.spinner` with `aria-hidden="true"` and the visible text `Checking file…`, and the spinner's computed
  `animation-name` is `spin`; after the release the AC-03 result shows. With reduced motion emulated
  (`prefers-reduced-motion: reduce`), the spinner shows and its computed `animation-name` is `none`. When file A is
  chosen, then file B (the 3-valid file), and B's read is released before A's, only B's result shows after both.
  (PL-03, PL-06)
- **AC-09** (check: e2e): Given the start state and only the keyboard, when the test presses Tab once, then the focus
  is on `#file-input` and the browse button's computed outline is `3px` `solid` `rgb(11, 79, 156)`; when it presses
  Enter, a file chooser opens; it chooses the sample and the AC-03 result shows. Pressing Space on the focused input
  also opens the file chooser. (PL-06)
- **AC-10** (check: e2e): Given a viewport of 1280 × 600 and a generated CSV of 200 rows that each break the Totals
  check, when the test chooses it and scrolls `.table-wrap` to the bottom, then the header row's top edge is within
  1 px of the top edge of `.table-wrap`, and the page itself scrolled 0 px. Given a viewport of 360 × 740 and the
  sample, the page has no horizontal scroll (`document.documentElement.scrollWidth` ≤ `clientWidth`), and all three
  tiles are inside the viewport's width. (PL-05)
- **AC-11** (check: e2e): Given a CSV whose vendor in row 2 is `<img src=x onerror=alert(1)>` and whose date is
  empty, when the test chooses it, then `#result` holds no `img` element, the vendor text does not appear as markup,
  no dialog opens (Playwright `dialog` event), the error table shows row 2 with `Required field 'date' is empty.`,
  and there is no page error. (THR-03, PL-07)
- **AC-12** (check: e2e): Given no page server, when the test opens `index.html` with a `file://` URL and chooses the
  sample, then the AC-03 result (14 / 6 / 8) shows and there is no page error. (PL-07; the README's "Open `index.html`
  from disk")
- **AC-13** (check: e2e): Given every test of the suite, when it runs, then the page makes no request to any host
  other than the page server (or, in AC-12, no request that is not a `file://` URL of the repository): a test-wide
  request listener fails the test on the first such request. (PL-07; the README's "Nothing is sent, stored or loaded
  from another site")
- **AC-14** (check: e2e): Given a test that fails, when the suite finishes, then the folder
  `tests/App.E2ETests/TestResults/e2e/<test name>/` holds a `screenshot.png` of the page at the moment of failure and a
  Playwright `trace.zip`; a passing test leaves no files there. The README section of A-07 names this folder.
- **AC-15** (check: unit): Given the page server, when a test asks for `/index.html`, `/src/page.js` and
  `/samples/sample-invoices.csv`, then each answers 200 with the file's bytes and the content types `text/html`,
  `text/javascript` and `text/csv`; `/../App.sln`, `/%2e%2e/App.sln`, `/.git/config`, `/missing.js` answer 404; a
  `POST /index.html` answers 405; and the server listens on `127.0.0.1` only. (THR-01)

## Examples

### AC-01: running the suite

| Starting state | Action | Result |
|---|---|---|
| Chromium installed | `dotnet test tests/App.E2ETests --nologo` | all tests pass, `Failed: 0` |
| any | `dotnet test --nologo` in the root | runs `tests/App.Tests` only; the same test count as on `main` |
| Chromium not installed | `dotnet test tests/App.E2ETests --nologo` | fails; output contains `playwright.ps1 install chromium` |

### AC-02: start state

| Check | Expected |
|---|---|
| `document.title` | `Invoice CSV checker` |
| requests with status 200 | `/index.html`, `/src/page.css`, `/src/invoice-validator.js`, `/src/page.js` (any order) |
| other requests | none, or `/favicon.ico` only (its 404 is allowed) |
| `#result` text | `` (empty) |
| page errors | 0 |

### AC-03: the sample in the browser (today's result, which does not change)

| # | Row | Invoice number | Rule | Message |
|---|---|---|---|---|
| 1 | 5 | INV-1004 | Date format | `Date '2024-02-30' is not a valid date in YYYY-MM-DD format.` |
| 2 | 7 | INV-1006 | Required field | `Required field 'vendor' is empty.` |
| 3 | 8 | INV-1007 | Date format | `Date '15/02/2024' is not a valid date in YYYY-MM-DD format.` |
| 4 | 9 | INV-1008 | Numeric value | `Value 'abc' in column 'net' is not a valid number.` |
| 5 | 11 | INV-1010 | Duplicate invoice number | `Invoice number 'INV-1010' also appears in row 12.` |
| 6 | 12 | INV-1010 | Duplicate invoice number | `Invoice number 'INV-1010' also appears in row 11.` |
| 7 | 13 | INV-1011 | Totals check | `net + vat = 1452.00 but total is 1500.00 (difference 48.00, allowed 0.01).` |
| 8 | 14 | INV-1012 | Required field | `Required field 'vendor' is empty.` |
| 9 | 14 | INV-1012 | Required field | `Required field 'total' is empty.` |
| 10 | 14 | INV-1012 | Date format | `Date '2024-13-01' is not a valid date in YYYY-MM-DD format.` |

Tiles: `Total rows` 14, `Valid rows` 6, `Rows with errors` 8. Chips: `Required field` 3,
`Duplicate invoice number` 2, `Date format` 3, `Numeric value` 1, `Totals check` 1.

### AC-04: drag and drop

| Starting state | Action | Result |
|---|---|---|
| start | `dragenter`, `dragover` with the sample | `#drop-area` has class `over`; background `rgb(230, 240, 251)` |
| class `over` | `dragleave` | class `over` gone |
| start | `dragover`, `drop` with the sample | class `over` gone; 14 / 6 / 8 and the 10-row table |
| start | `drop` with an empty `DataTransfer` | `#result` stays empty |

### AC-05: file errors in the browser

| File chosen | Content | Message in `.message-error` |
|---|---|---|
| `notes.txt` | `hello` | `Only .csv files can be checked.` |
| `big.csv`, 10 485 761 bytes (generated in the temp folder) | valid rows | `The file is larger than 10 MB and was not checked.` |
| `empty.csv` | 0 bytes | `The file is empty. Choose a CSV file with a header row and at least one invoice row.` |
| `header.csv` | `invoice_number,vendor,date,net,vat,total\n` | `The file has a header row but no invoice rows.` |
| `missing.csv` | `invoice_number,vendor,date,net,total\nINV-1,A,2024-01-15,1.00,1.00\n` | `Missing required column(s): vat. No rows were checked.` |
| `quote.csv` | `invoice_number,vendor,date,net,vat,total\nINV-1,"Open,2024-01-15,1.00,0.21,1.21\n` | `The file could not be read: a quoted field that starts in row 2 is not closed.` |

Edge case: a file of 10 485 760 bytes or less is not rejected for its size (the NFR-01 file proves it).

### AC-06, AC-07: success and replacing a result

| Starting state | Action | Today and after |
|---|---|---|
| start | choose the 3-valid file | tiles 3 / 3 / 0; chips 0, 0, 0, 0, 0; `All 3 rows are valid.`; no table |
| start | choose the 3-valid file named `UPPER.CSV` | the same result (the extension check ignores case) |
| sample result | choose the 3-valid file | only the 3-valid result |
| 3-valid result | choose `notes.txt` | only `Only .csv files can be checked.` |
| sample result | choose the sample again | the sample result again (the input is cleared after each choice) |

### AC-08: checking state (held read)

| Starting state | Action | Result |
|---|---|---|
| start, read held | choose the sample | `.spinner[aria-hidden="true"]`, `Checking file…`, `animation-name` `spin` |
| reading the sample | release the read | the 14 / 6 / 8 result |
| reduced motion, read held | choose the sample | spinner shown, `animation-name` `none` |
| start, reads held | choose A (sample), choose B (3-valid), release B, release A | only `All 3 rows are valid.` |

### AC-09: keyboard

| Starting state | Key | Result |
|---|---|---|
| start, focus on the page body | Tab | `document.activeElement.id` = `file-input`; browse outline `3px solid rgb(11, 79, 156)` |
| focus on `#file-input` | Enter | file chooser event; choose the sample → 14 / 6 / 8 |
| focus on `#file-input` | Space | file chooser event |

### AC-10: layout

| Viewport | File | Action | Result |
|---|---|---|---|
| 1280 × 600 | 200 rows, each `net + vat ≠ total` | scroll `.table-wrap` to the bottom | `th` top − `.table-wrap` top ≤ 1 px; `window.scrollY` = 0 |
| 360 × 740 | sample | none | `scrollWidth` ≤ `clientWidth`; each `.tile` right edge ≤ 360 |

### AC-11: a crafted CSV

| Content (row 2) | Result |
|---|---|
| `INV-1,<img src=x onerror=alert(1)>,,100.00,21.00,121.00` | no `img` in `#result`; no dialog; table row `2`, `INV-1`, `Required field`, `Required field 'date' is empty.` |

### AC-12, AC-13: opened from disk; nothing sent

| Page opened as | Action | Result |
|---|---|---|
| `file:///<repo>/index.html` | choose the sample | 14 / 6 / 8; no page error |
| any test | a request to a host other than `127.0.0.1:<port>` | the test fails and names the URL |

### AC-14: failure evidence

| Test outcome | Files in `tests/App.E2ETests/TestResults/e2e/<test name>/` |
|---|---|
| failed | `screenshot.png`, `trace.zip` |
| passed | none |

### AC-15: page server

| Request | Answer |
|---|---|
| `GET /index.html` | 200, `text/html` |
| `GET /src/page.js` | 200, `text/javascript` |
| `GET /samples/sample-invoices.csv` | 200, `text/csv` |
| `GET /../App.sln`, `GET /%2e%2e/App.sln` | 404 |
| `GET /.git/config` | 404 |
| `GET /missing.js` | 404 |
| `POST /index.html` | 405 |

## Non-functional requirements

- **NFR-01**: In the e2e suite, the result of a generated file of 10 485 760 bytes or less (but more than
  10 400 000 bytes), whose every row breaks the Totals check, shows in under 5 s, measured from the file choice to
  the visible `.table-wrap` (check: e2e test `NFR01_ten_mb_file_under_5_s`; the target is the README's and the earlier
  spec's NFR-01).
- **NFR-02**: The whole e2e suite runs in under 3 minutes on the test machine once Chromium is installed (check: the
  duration that `dotnet test tests/App.E2ETests --nologo` prints).
- **NFR-03**: Each test waits for a state with Playwright's auto-waiting locators and expectations, with a timeout of
  at most 10 s; no fixed sleep (`Thread.Sleep`, `Task.Delay`, `WaitForTimeoutAsync`) is in the test project (check: a
  source scan test in the e2e suite).

## Threats

- **THR-01**: a process on the network, or a crafted URL, reads files outside the page's folder (`.git`, the
  solution, a local secret) from the page server → the server binds to `127.0.0.1` only, answers only `GET` and
  `HEAD`, resolves the path, serves it only when it stays inside the repository root and does not start with a dot
  folder, and returns 404 otherwise (check: AC-15).
- **THR-02**: the new test dependency `Microsoft.Playwright` brings a package with a known vulnerability (A03) → use
  a maintained release with no known advisory, only in the test project, never in the page (check: the runner's
  osv-scanner passes; `SourceScanTests` still finds no `package.json` and no import in `src`).
- **THR-03**: a crafted CSV value runs script in the user's browser (A05; ASVS V1, V3) → the page keeps setting values
  as text only; the e2e suite proves it in a real browser (check: AC-11).

## Edge-case scan

- `lifecycle`: n/a, nothing is stored.
- `identity`: n/a, no stored data; duplicate invoice numbers in a file are part of AC-03 (rows 11 and 12).
- `data-volume`: NFR-01 (10 MB file), AC-05 (10 485 761 bytes rejected), AC-10 (200-row table).
- `concurrency`: covered by AC-08 (a second file chosen before the first is read) and AC-07.
- `outside-calls`: covered by AC-13 (the page calls no other host) and A-03 (the one-time Chromium download).
- `ui-states`: AC-02 (start), AC-04 (drag over), AC-05 (file errors), AC-06 (success), AC-08 (checking), AC-03 (errors).
- `accessibility`: AC-09 (keyboard, focus outline), AC-08 (reduced motion), AC-02 (`aria-live`); Lighthouse and the
  screen reader stay manual (A-05).
- `rate-limits`: n/a, no service.
- `observability`: AC-14 (screenshot and trace on failure), AC-01 (clear message without Chromium).
- `compliance`: A-09 (made-up test data only), AC-13.
- `terminology`: A-11 and the terms above the criteria.

## AC coverage

Roadmap row: none (no roadmap or system spec exists).

## Human checkpoints

- **HC-01**: before the first QA run of this work item, a person makes sure the machine that runs the checks can
  download Chromium once (network access to the Playwright download site) and runs the install command of A-03.
  It blocks the QA step.
- **HC-02**: the manual "accessibility check" (Lighthouse, screen reader) and the Edge and Firefox parts of the
  "style walk" stay manual before a release (A-05). They do not block this work item.

## Out of scope

- Any change to `index.html`, `src/page.js`, `src/page.css` or `src/invoice-validator.js`. A defect the suite finds
  is reported and fixed in its own work item.
- Firefox, WebKit and Edge in the automated suite (A-02).
- Visual comparison of screenshots (pixel diffs), Lighthouse in the suite, screen reader tests.
- A CI pipeline (the repository has none); adding the suite to `App.sln` or to the default `dotnet test` run.
- The FileReader `onerror` path in a real browser (a real browser cannot be made to fail a read on demand; the unit
  test `AC06_states` "unreadable" keeps it).
- Changes to the other client projects.

## Sources

- Repository: `README.md`, `index.html`, `src/page.js`, `src/invoice-validator.js`, `src/page.css`,
  `samples/sample-invoices.csv`, `App.sln`, `tests/App.Tests/*`, `tests/App.PerfTests/App.PerfTests.csproj`.
- Capability spec: `/specs/docs/spec/capabilities/page-layout/spec.md` (PL-01 to PL-07).
- Earlier work items: `.factory9/changes/add-export-filtering-and/spec.md` and `plan.md` (manual checks, state
  texts, e2e out of scope then), `.factory9/changes/mini-mica-building-something/plan.md` (dotnet environment, no
  Node.js), `novi-test-item/spec.md` (e2e out of scope then).
- Environment: `dotnet` and `pwsh` are on the path; no Node.js and no installed browser.

## Assumptions

- **A-01**: The suite uses Playwright for .NET (`Microsoft.Playwright`) with xUnit, in a new project
  `tests/App.E2ETests` on .NET 8. Why: the project's environment is .NET with no Node.js; the tests are xUnit;
  Playwright is the e2e tool the factory's web foundation names, and `pwsh` is present for its install script.
- **A-02**: The suite runs in headless Chromium only. Why: one engine keeps the suite in one PR and its runtime short;
  Edge is Chromium; Firefox stays in the manual "style walk".
- **A-03**: Chromium is installed once with
  `pwsh tests/App.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium` after a first build. Why: the standard
  Playwright for .NET install path.
- **A-04**: The e2e project is not added to `App.sln`; it runs with `dotnet test tests/App.E2ETests --nologo`. Why:
  the existing pattern of `tests/App.PerfTests`; the default `dotnet test --nologo` must keep working on a machine
  without a browser.
- **A-05**: Lighthouse, the screen reader and the visual look in Edge and Firefox stay manual (README "Before a
  release"). The README's "style walk" text is shortened to what is still manual, and points to the suite for the rest.
- **A-06**: The checking state is made visible with a test-only Playwright init script that holds
  `FileReader.readAsText` until the test releases it (AC-08). The page code is not changed for testing. Why: a real
  read of a small file ends too fast to see the spinner reliably.
- **A-07**: The README gets a section "Run the e2e tests" with the install command, the run command, the failure
  folder of AC-14 and the list of flows covered. Why: the README already documents each test command.
- **A-08**: The page server is written in the test project with .NET's own libraries (for example `HttpListener` or
  a minimal Kestrel host), not a new package. The test files of AC-05, AC-10 and NFR-01 are generated in a temporary
  folder per test and deleted after it. Why: no extra dependency (THR-02); tests stay independent.
- **A-09**: All test data is the existing sample file or generated rows with made-up values (`INV-1`, `Vendor A`).
  Why: shared rule 7; no real invoice data.
- **A-10**: Every test fails on the first page error (as defined in the terms). Why: a CSP or
  script error is a defect the unit tests cannot see.
- **A-11**: The suite and the README use the words of the terms above the criteria (drop zone, browse button, tile, rule chip, rule badge, sample, page error), the same as `page-layout`, the README and the page texts. Test names start with the AC id they prove (for example `AC03_sample_through_browse`). Why: no glossary exists; the earlier work items use these words and the existing tests name their AC ids the same way.

## Open questions

none
