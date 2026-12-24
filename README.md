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
2. Choose `samples/sample-invoices.csv` ("Choose CSV file" or drop it on the drop area).
3. The expected result:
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

The call to action ("Choose CSV file") is orange; headings and the keyboard focus outline are blue. Colours and
contrast are checked by `tests/App.Tests/PageStyleTests.cs`. Before sign-off a person runs two manual checks: the
"style walk" (button look, hover, focus, disabled state, blue heading, in Chrome, Edge and Firefox) and the
"accessibility check" (keyboard only use and a Lighthouse accessibility score of 100 on the start and errors states).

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
