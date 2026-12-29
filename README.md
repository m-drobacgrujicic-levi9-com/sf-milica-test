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
`tests/App.Tests/PageRenderTests.cs`, with the fake page in `tests/App.Tests/PageHarnessTests.cs`. The page has no
inline styles and no SVG links, so the Content-Security-Policy does not block anything (`SourceScanTests`).

Before sign-off a person runs two manual checks:

- **Style walk** (AC-13, NFR-01, NFR-02): in Chrome, Edge and Firefox, at 1280 px and at 360 px width, follow the steps of
  the spec: drag the sample over the drop zone and away, scroll the table box, load the sample at 360 px, check each
  state at 200 % zoom, and choose a generated 10 MB file (the result must show in under 5 s; with reduced motion on, the
  spinner shows but does not turn).
- **Accessibility check** (AC-12): keyboard only (Tab to `browse`, Enter or Space opens the picker, choose the sample,
  read the result), a screen reader that reads the result out, and a Lighthouse accessibility score of 100 on the start,
  errors and success states.

## Run the tests

You need the .NET 8 SDK. No browser and no Node.js are needed.

```
dotnet test --nologo
```

Run it in the repository root. The tests load the same `src/invoice-validator.js` that the page loads, in the Jint
JavaScript engine.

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
- `tests/App.PerfTests`: the timing test
