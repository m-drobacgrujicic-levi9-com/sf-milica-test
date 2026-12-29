# Invoice CSV check

A single web page that checks an invoice CSV file for data problems before it goes to accounting. It runs only in
your browser: the file never leaves your computer. Nothing is sent, stored or loaded from another site.

The page checks five rules, in this order, and shows a summary and a table with every broken rule per row:

1. Required field
2. Duplicate invoice number
3. Date format
4. Numeric value
5. Totals check (net + vat = total, within 0.01)

## Open the tool

No build and no install are needed.

- Open `index.html` from disk (double-click it, or use "Open file" in the browser) in current Chrome, Edge or Firefox, or
- serve the repository folder with any static file server and open its address.

## Try it with the sample

1. Open the tool.
2. Drop `samples/sample-invoices.csv` on the drop zone, or press `browse` and choose it.
3. The expected result, shown as summary tiles and rule chips:
   - total rows: 14
   - valid rows: 6
   - rows with errors: 8
   - errors per rule: Required field 3, Duplicate invoice number 2, Date format 3, Numeric value 1, Totals check 1

## Limits

- Only `.csv` files.
- At most 10 MB.
- UTF-8 text (a byte order mark is accepted).
- Comma-separated values.

## Look

The page is one card with a drop zone (drag a file over it, or press `browse`), a checking state, a file error state
and a success state, then summary tiles, one rule chip per rule with its count, and an error table. The table has a
header row that stays visible while the table box scrolls. Colours and contrast are checked by
`tests/App.Tests/PageStyleTests.cs`; what the page renders in each state is checked by
`tests/App.Tests/PageRenderTests.cs`, which run the page script against a small fake page (`tests/App.Tests/PageHarness.cs` and `tests/App.Tests/FakeDom.js`). The page has no
inline styles and no SVG links, so the Content-Security-Policy does not block anything (`SourceScanTests`).

The e2e suite (see "Run the e2e tests") covers the rest of the look and the flows. Before a release a person runs
only the checks that stay manual:

- **Browser look**: open the page in Edge and Firefox and look at each state (the suite runs Chromium only).
- **Zoom**: check each state at 200 % zoom.
- **Screen reader**: a screen reader reads the result out.
- **Lighthouse**: an accessibility score of 100 on the start, errors and success states.

## Run the tests

You need the .NET 8 SDK. No browser and no Node.js are needed.

```
dotnet test --nologo
```

Run it in the repository root. The tests load the same `src/invoice-validator.js` that the page loads, in the Jint
JavaScript engine.

## Run the e2e tests

The e2e tests drive the real page in Chromium. They need the .NET 8 SDK and a one-time browser install (network access
is needed once):

```
dotnet build tests/App.E2ETests
pwsh tests/App.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium
```

Then run:

```
dotnet test tests/App.E2ETests --nologo
```

The suite is not part of the root `dotnet test --nologo`. The tests serve the page from a small server that listens on
127.0.0.1 only. When a test fails, its evidence is in `tests/App.E2ETests/TestResults/e2e/<test name>/`: `screenshot.png`
and `trace.zip` (open the trace with `playwright.ps1 show-trace`).

Flows covered: the start state; the browse button; dropping a file on the drop zone (drag over, leave, empty drop);
file errors; the success state; the errors state with tiles, rule chips, rule badges and the table; a second file
replacing the first (and the same sample twice); keyboard use of the browse button; a 360 px layout without sideways
scroll; the sticky table header; reduced motion; a 10 MB file in under 5 s; the checking state and the latest file
winning; a crafted CSV whose values stay text and show no page error; the sample opened from disk (`file://`).

## Timing check

The timing test for large files is not part of the normal run:

```
dotnet test tests/App.PerfTests --nologo
```

## File layout

- `index.html`: the page
- `src/invoice-validator.js`: the checking logic (one plain script, used by the page and the tests)
- `src/page.js`: the page behaviour
- `src/page.css`: the page styles
- `samples/`: the sample CSV file
- `tests/App.Tests`: the unit tests
- `tests/App.E2ETests`: the e2e tests (Playwright, Chromium)
- `tests/App.PerfTests`: the timing test
