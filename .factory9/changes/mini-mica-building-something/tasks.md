# Tasks: mini-mica-building-something

## Wave 1

### T1: Create the test project skeleton

Run the environment's scaffold commands in the empty repository: App.sln, tests/App.Tests (xUnit, in the solution, with JunitXml.TestLogger), and the .NET .gitignore. Keep README.md as it is. `dotnet test --nologo` must pass on the skeleton.

- Acceptance: none
- Files: none

## Wave 2

### T2: Logic file contract, CSV parser, header check, empty results and file check, with the Jint harness

Add Jint 4.18.2 to tests/App.Tests/App.Tests.csproj (`dotnet add tests/App.Tests package Jint --version 4.18.2`). Delete the scaffold's UnitTest1.cs.

Harness: tests/App.Tests/RepoPaths.cs finds the repository root by walking up from the test's base directory to App.sln, and gives the paths of repository files. tests/App.Tests/JsValidator.cs is the only class that makes a Jint engine: it reads src/invoice-validator.js through RepoPaths, parses it once (Engine.PrepareScript), and for each call runs a new engine. It passes the input with SetValue, evaluates `JSON.stringify(InvoiceCsv.<fn>(...))`, and deserializes the JSON into C# records (ValidationResult, Summary, RowError, FileCheck, ParseResult). No test class makes its own engine.

src/invoice-validator.js: a classic script (no import/export, no require) wrapped in an IIFE that sets one global `InvoiceCsv` (`globalThis.InvoiceCsv = ...`). Plain ES2020, no library. It defines once:
- RULES = ['Required field','Duplicate invoice number','Date format','Numeric value','Totals check'] and REQUIRED_COLUMNS = ['invoice_number','vendor','date','net','vat','total'].
- checkFile(name, size): the name must end in .csv (case-insensitive), else `Only .csv files can be checked.`. The size must be at most 10485760, else `The file is larger than 10 MB and was not checked.`. Returns {ok:true} or {ok:false,message} (AC-12).
- parseCsv(text): one linear pass (char index, no regex backtracking, no repeated string concatenation in loops beyond the field buffer). Strip a leading U+FEFF. Accept CRLF and LF. RFC 4180 quotes: commas, doubled quotes and line breaks inside quotes. Skip blank lines (only spaces). Each record has `line` = the file line where it starts (A-05; a line break inside quotes moves the counter). An unclosed quote gives {ok:false,message:`The file could not be read: a quoted field that starts in row <n> is not closed.`}, with n = the line where the quoted field starts.
- validateCsv(text): a file with no records → status 'empty', message `The file is empty. Choose a CSV file with a header row and at least one invoice row.`. The first record is the header: names trimmed, matched case-insensitively, the first of a repeated name wins (A-15), extra columns ignored. Missing columns → status 'file-error', `Missing required column(s): <missing names in REQUIRED_COLUMNS order, joined by ', '>. No rows were checked.` (the header check comes before the header-only check). No data records → status 'header-only', `The file has a header row but no invoice rows.`. Parse failure → status 'file-error' with the parser's message. Non-checked results have summary null and errors [].
- Otherwise status 'checked': for each record, take the six values trimmed (missing values are empty, extra values ignored: A-04, A-06) and run a list of per-row checks in rule order (empty in this task; T3 and T7 add them). Each error is {row: record.line, invoiceNumber: trimmed invoice_number or '', rule, message}. Sort errors by row, then by RULES index (stable). Build summary {totalRows, validRows, rowsWithErrors, perRule with all five names, 0 included} from the errors. message = `All <n> rows are valid.` when there are no errors, else null.
This shape is the contract that T3, T5 and T7 use; write it as a short comment at the top of the file.

Tests (xUnit, via JsValidator): ParsingTests (AC-01: the quoted comma, doubled quote, line break inside quotes giving rows 2 and 4, BOM + CRLF + final CRLF with 1 row and status checked, the unclosed quote message; also a direct parseCsv test of the record values). HeaderTests (AC-02: the seven header examples; rows checked means status 'checked'). EmptyFileTests (AC-03: the five examples). FileAcceptanceTests (AC-12: the six name and size examples).

- Acceptance: AC-01, AC-02, AC-03, AC-12, THR-03
- Files: `tests/App.Tests/App.Tests.csproj`, `tests/App.Tests/UnitTest1.cs`, `tests/App.Tests/RepoPaths.cs`, `tests/App.Tests/JsValidator.cs`, `src/invoice-validator.js`, `tests/App.Tests/ParsingTests.cs`, `tests/App.Tests/HeaderTests.cs`, `tests/App.Tests/EmptyFileTests.cs`, `tests/App.Tests/FileAcceptanceTests.cs`
- After: T1

## Wave 3

### T3: Per-row rules: required field, date format, numeric value and totals check

In src/invoice-validator.js add four per-row checks to T2's list, in rule order, using RULES and REQUIRED_COLUMNS (no second copy of names or texts). Keep T2's result shape.
- Required field (AC-04): one error per empty trimmed value, in REQUIRED_COLUMNS order: `Required field '<column>' is empty.`.
- Date format (AC-06): only for a non-empty date. Passes only for /^\d{4}-\d{2}-\d{2}$/ and a real calendar date (month 1-12, day 1..days of month, Feb 29 only in leap years: divisible by 4 and not by 100, or by 400). Else `Date '<value>' is not a valid date in YYYY-MM-DD format.`.
- Numeric value (AC-07): for each non-empty net, vat, total: /^-?\d+(\.\d+)?$/, else `Value '<value>' in column '<column>' is not a valid number.`.
- Totals check (AC-08, A-07): only when net, vat and total are all non-empty valid numbers (AC-09). Scale each value to BigInt with d = max(2, the most decimals among the three) decimals. Pass when |net + vat - total| <= 10^(d-2). Else `net + vat = <sum> but total is <total> (difference <diff>, allowed 0.01).` with each number formatted from its scaled BigInt with d decimals (sign kept, leading zero kept, e.g. -0.50). No Number/parseFloat arithmetic on amounts.
- An empty value gives only its Required field error (AC-09).
Tests: tests/App.Tests/RowRuleTests.cs, via JsValidator: every example row of AC-04, AC-06, AC-07 (net and at least one case each for vat and total), AC-08, AC-09, the credit note row, and the AC-01 short row (`Required field 'total' is empty.`) and long row (no errors).

- Acceptance: AC-01, AC-04, AC-06, AC-07, AC-08, AC-09
- Files: `src/invoice-validator.js`, `tests/App.Tests/RowRuleTests.cs`
- After: T2

### T4: Timing test project for NFR-01

Create tests/App.PerfTests (xUnit, net8.0, same package versions as tests/App.Tests: xunit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, Jint 4.18.2). Do NOT add it to App.sln, so `dotnet test --nologo` has no wall-clock bound. Link tests/App.Tests/JsValidator.cs and tests/App.Tests/RepoPaths.cs with <Compile Include=... Link=...>; do not copy them and do not change them. ValidatorPerfTests: generate the header and 10 000 valid rows (about 600 KB, unique invoice numbers, valid dates and totals), warm up once, then assert one validateCsv call takes under 2 s and returns status 'checked' with totalRows 10000 and no errors (NFR-01). Second test for THR-03 (one pass): time 10 000 and 40 000 rows and assert the larger takes less than 8x the smaller. Run with `dotnet test tests/App.PerfTests --nologo`; note the measured times in the task report.

- Acceptance: NFR-01, THR-03
- Files: `tests/App.PerfTests/App.PerfTests.csproj`, `tests/App.PerfTests/ValidatorPerfTests.cs`
- After: T2

### T5: The page: choose or drop a CSV file and show the result, with the source scan tests

index.html loads only src/page.css, src/invoice-validator.js and src/page.js with relative paths and classic <script> tags (no type=module), no other origin, no font or CDN. English texts (A-12). Start screen: title, one line saying the file stays on this computer, a real <label> 'Choose CSV file' tied to <input type="file" accept=".csv"> reachable by Tab and opened with Enter/Space, and a drop area beside it (not the only way in). Below, one result region with aria-live="polite".
src/page.js: on choose or drop, call InvoiceCsv.checkFile(file.name, file.size) first; a refused file shows only its message and is not read. Else show `Checking file…`, read with FileReader.readAsText(file, 'utf-8'), call InvoiceCsv.validateCsv. A counter of the latest file drops stale results (a second file chosen before the first is read shows only the second). Each new file clears the previous result. Render by status: 'checked' → summary (total rows, valid rows, rows with errors, one count per rule in RULES order) above a table with <th> columns Row, Invoice number, Rule, Message, or the summary and the success message; any other status → only its message. Every value and message is set with textContent / createElement / text nodes (THR-01). No fetch, XMLHttpRequest, WebSocket, sendBeacon, import(, storage or cookies, no innerHTML/outerHTML/insertAdjacentHTML/document.write, no console. src/page.css: visible focus, contrast for WCAG AA, readable table on a narrow screen.
Tests: tests/App.Tests/SourceScanTests.cs (via RepoPaths) scans index.html and every src/*.js: none of `fetch(`, `XMLHttpRequest`, `WebSocket`, `sendBeacon`, `import(` (NFR-02); no http:// or https:// in a src or href attribute; every script src and stylesheet href in index.html is a relative path to an existing repository file (NFR-06); none of `localStorage`, `sessionStorage`, `indexedDB`, `document.cookie` (NFR-05); none of `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write` (THR-01); no package.json in the repository root (NFR-06); no `require(` or `import ` statement in src. The manual checks (AC-13 page walk incl. the `<img src=x onerror=alert(1)>` vendor, AC-14, NFR-03, NFR-04) stay with QA.

- Acceptance: AC-13, AC-14, NFR-02, NFR-03, NFR-04, NFR-05, NFR-06, THR-01, THR-02
- Files: `index.html`, `src/page.js`, `src/page.css`, `tests/App.Tests/SourceScanTests.cs`
- After: T2

### T6: README: open the tool, check the sample, run the tests

Rewrite README.md (it holds only a title). Sections: what the tool does (the five rules, browser-only, the file never leaves the computer); open it (open index.html from disk in current Chrome, Edge or Firefox, or serve the folder with any static file server; no build, no install); try it with samples/sample-invoices.csv and the expected result (total 14, valid 6, rows with errors 8, per rule 3/2/3/1/1); the limits (.csv only, at most 10 MB, UTF-8, comma-separated); run the tests (needs the .NET 8 SDK; `dotnet test --nologo` in the repository root; the tests load the same src/invoice-validator.js in the Jint engine, no browser and no Node.js); the timing check (`dotnet test tests/App.PerfTests --nologo`, not part of the normal run); the file layout (index.html, src/invoice-validator.js, src/page.js, src/page.css, samples/, tests/App.Tests, tests/App.PerfTests).

- Acceptance: AC-16, AC-15
- Files: `README.md`
- After: T2

## Wave 4

### T7: Duplicate invoice numbers, summary tests and the sample file

In src/invoice-validator.js add the Duplicate invoice number check (AC-05, A-08) to T2's per-row check list, in its place in rule order (after Required field). Before the row loop build one map from the trimmed non-empty invoice_number (case-sensitive) to its row numbers; a row whose number has other rows gets `Invoice number '<number>' also appears in row <n>.` (one other) or `... also appears in rows <n1>, <n2>.` (several, ascending, joined by ', '). Keep T2's result shape and T3's checks.
Copy /factory-work-item/files/sample-invoices.csv byte for byte to samples/sample-invoices.csv (`cp`; do not retype it).
Tests (via JsValidator and RepoPaths): tests/App.Tests/DuplicateAndSummaryTests.cs: every AC-05 example and every AC-10 example (summary counts, one count per row in rowsWithErrors, sort by row then rule order, blank line counted in row numbers, success message `All 3 rows are valid.`). tests/App.Tests/SampleFileTests.cs (AC-11): reads samples/sample-invoices.csv and asserts the summary (14, 6, 8; Required field 3, Duplicate invoice number 2, Date format 3, Numeric value 1, Totals check 1) and the exact list of 10 errors in the order of the AC-11 table. Put a comment at the top of SampleFileTests that maps each case AC-15 lists (each rule pass and fail, a row with several errors, a missing header column, an empty file, a quoted field with a comma, a credit note) to its test method.

- Acceptance: AC-05, AC-10, AC-11, AC-15
- Files: `src/invoice-validator.js`, `samples/sample-invoices.csv`, `tests/App.Tests/DuplicateAndSummaryTests.cs`, `tests/App.Tests/SampleFileTests.cs`
- After: T3
