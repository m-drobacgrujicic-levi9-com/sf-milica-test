# Spec: Invoice CSV check (mini-mica-building-something)

## Summary

Today a finance user has no tool that finds data problems in an invoice CSV before it goes to accounting, so the problems are found later, by hand. This work item builds one web page that runs fully in the browser. The user chooses or drops a `.csv` file. The page then shows a summary and a table of every broken rule per row, or a success message. The rules are: required fields, duplicate invoice numbers, date format, numeric amounts, and net + vat = total within 0.01. The validation logic is a separate plain JavaScript file. Its unit tests run without a browser, under the project's test command `dotnet test` (A-01). The repository also gets a README and the sample CSV of the work item.

- Decisions needed: none open. The defaults for the gaps are A-01 to A-15: the stack and test command, the file limits, the message texts and the parsing details.
- Risks:
  - Floating-point rounding in the totals check (AC-08, A-07).
  - A page opened from disk (`file://`) cannot load ES modules in some browsers, so the logic is a classic script (A-01, NFR-03).
  - The project's environment is .NET 8 with no Node.js installed. The plans of the two earlier specs of this tool had to replace `node --test` with `dotnet test`. This spec names `dotnet test` from the start (A-01).
  - Two earlier work items specify the same tool and are not merged (`novi-test-item`, `workitem-sa-standard-mini`). This spec keeps their rule names, messages and capability ids, so the results cannot disagree (A-14).
- Dependencies: none. No other work item, system, service, data source or person is needed, and the repository holds only `README.md`. The other client projects are not touched.
- Impact on data, security and privacy: no stored data, no backend and no authentication. The file is read only in the user's browser and is never sent or saved (AC-14, NFR-02, NFR-05). Values from the file are shown as text only (THR-01).
- Size: one pull request (one page, one logic script, its tests, the README and the sample file).
- No system spec, roadmap or capability spec exists, so this work item starts the capability `invoice-csv-validation`.

## User stories

- **US-1 (P1)**: As a finance user, I want to choose an invoice CSV and see every row that breaks a rule, with the row number and a clear message, so that I can fix the data before it goes to accounting.
- **US-2 (P1)**: As a finance user, I want a summary (total rows, valid rows, rows with errors, errors per rule), so that I can see at a glance how much needs fixing.
- **US-3 (P1)**: As a finance user, I want my invoice file to stay on my computer, so that no invoice data leaks.
- **US-4 (P2)**: As a finance user, I want a clear message for an empty file, a file with only a header, a missing column or a wrong file, so that I never face a blank page.
- **US-5 (P2)**: As a developer, I want the validation logic separate from the page and tested without a browser, with a README and a sample file, so that I can change and try the tool safely.

## Acceptance criteria

Terms:
- A **row** is one data record of the file. The header and blank lines are not rows.
- The **row number** is the row's position in the file, counting the header as row 1 (A-05).
- An **error** is one broken rule for one row. For `Required field`, each empty column is one error.
- The five rule names are `Required field`, `Duplicate invoice number`, `Date format`, `Numeric value` and `Totals check`. They are used everywhere, in this order (the "rule order").
- Values and header names are trimmed of surrounding spaces before any check (A-04).

- **AC-01** (check: unit): Given CSV text that has any of these:
  - quoted fields with a comma, a doubled quote `""` or a line break inside the quotes;
  - CRLF or LF line endings;
  - a UTF-8 byte order mark (BOM);
  - a final line break,

  when the validator parses it, then:
  - each quoted field is one value with the quotes removed (`"Globex, Inc."` → `Globex, Inc.`, `"Say ""hi"""` → `Say "hi"`);
  - the BOM is not part of the first column name;
  - a final line break adds no row.

  A quoted field that is not closed by the end of the file gives the file-level error `The file could not be read: a quoted field that starts in row <n> is not closed.`, and no rows are checked. (ICV-11)
- **AC-02** (check: unit): Given a header row, when the validator reads it, then the columns `invoice_number`, `vendor`, `date`, `net`, `vat` and `total` are found in any order, matched case-insensitively after trimming. Extra columns are ignored. When one or more of these columns are missing, the result is one file-level error, `Missing required column(s): <the missing names in the order above, comma-separated>. No rows were checked.`, with no row errors and no summary. (ICV-02)
- **AC-03** (check: unit): Given an empty file (0 bytes, or only spaces and line breaks), when it is validated, then the result is the message `The file is empty. Choose a CSV file with a header row and at least one invoice row.` Given a file with a complete header and no rows (nothing, or only blank lines, after it), the result is `The file has a header row but no invoice rows.` Neither result has a summary or an error table. (ICV-10)
- **AC-04** (check: unit): Given a row, when the value of a required column is empty, then the row has one `Required field` error for each empty column: `Required field '<column>' is empty.` A row with all six values filled has no such error. (ICV-03)
- **AC-05** (check: unit): Given rows whose non-empty `invoice_number` values are equal (case-sensitive, after trimming), when they are validated, then each of those rows gets one `Duplicate invoice number` error:
  - `Invoice number '<number>' also appears in row <n>.` when there is one other row;
  - `Invoice number '<number>' also appears in rows <n1>, <n2>.` when there are several, in ascending order.

  A row whose invoice number is unique or empty gets no such error. (ICV-04)
- **AC-06** (check: unit): Given a non-empty `date`, when it is validated, then it passes only if it matches `YYYY-MM-DD` (exactly 4, 2 and 2 digits) and is a real calendar date (leap years included). Otherwise the row gets one `Date format` error: `Date '<value>' is not a valid date in YYYY-MM-DD format.` (ICV-05)
- **AC-07** (check: unit): Given non-empty `net`, `vat` and `total`, when they are validated, then each one passes only if it is an optional minus sign, one or more digits, and optionally a dot followed by one or more digits. Negative values pass (credit notes). Each value that fails gives one `Numeric value` error: `Value '<value>' in column '<column>' is not a valid number.` (ICV-06)
- **AC-08** (check: unit): Given a row whose `net`, `vat` and `total` are all valid numbers, when it is validated, then it passes if the absolute difference between `net + vat` and `total` is at most 0.01, computed without floating-point error (A-07). Otherwise the row gets one `Totals check` error: `net + vat = <sum> but total is <total> (difference <diff>, allowed 0.01).` Each number in the message has as many decimals as the most precise of the three values, and at least 2. (ICV-07)
- **AC-09** (check: unit): Given a row that breaks several rules, when it is validated, then all its errors are reported in rule order. `Required field` errors are in the column order of AC-02. An empty value gives only its `Required field` error (no `Date format` or `Numeric value` error). The totals check is skipped when any of `net`, `vat` or `total` is empty or not a valid number. (ICV-08)
- **AC-10** (check: unit): Given a file with rows, when it is validated, then the result has:
  - the summary: total rows, valid rows, rows with errors, and the error count of each of the five rules (0 included). A row with several errors counts once in "rows with errors".
  - the error list: each error has the row number, the invoice number (empty when the row has none), the rule name and the message. The list is sorted by row number, then by rule order.

  Blank lines are not rows, but they count in row numbers (A-05). A file with rows and no errors gives the success message `All <n> rows are valid.` (ICV-09)
- **AC-11** (check: unit): Given the work item's sample file, stored unchanged as `samples/sample-invoices.csv`, when it is validated, then the summary and the errors are exactly those of the AC-11 example. (ICV-09, ICV-13)
- **AC-12** (check: unit): Given a file the user chose or dropped, when its name and size are checked before it is read, then:
  - a name that does not end in `.csv` (case-insensitive) gives `Only .csv files can be checked.`;
  - a size above 10 485 760 bytes (10 MB) gives `The file is larger than 10 MB and was not checked.`;
  - a file refused for either reason is not read. (ICV-12)
- **AC-13** (check: manual): Given the page open in a browser, when the user chooses a file with the file picker or drops it on the drop area, then the page shows one of these:
  - the summary above the error table (columns: Row, Invoice number, Rule, Message);
  - the summary with the success message;
  - only the message of AC-01, AC-02, AC-03 or AC-12.

  While the file is read, a `Checking file…` status shows. Choosing another file replaces the previous result. When a second file is chosen before the first one is read, only the second file's result is shown. Manual check "page walk": a person walks the AC-13 example table and compares each screen with it. (ICV-09, ICV-10, ICV-12)
- **AC-14** (check: manual): Given the page open with the browser's developer tools, when the user checks the sample file, then the Network tab shows no request after the page has loaded, and the Application tab shows nothing written to cookies, localStorage, sessionStorage or IndexedDB. Manual check "local only". (ICV-01)
- **AC-15** (check: unit): Given a fresh checkout with the .NET 8 SDK, when a developer runs `dotnet test --nologo` in the repository root (the command the README names), then all tests run without a browser and pass. The tests include, for each of the five rules, at least one passing and one failing case. They also include a row with several errors, a missing header column, an empty file, a quoted field with a comma, and a credit note with negative amounts. The tests run the same JavaScript logic file the page loads (A-01). (ICV-13)
- **AC-16** (check: manual): Given a clean checkout, when a person follows only the README, then they can open the tool, check the included sample file and see the AC-11 result, and run the tests with the README's command. Manual check "README walk". (ICV-13)

## Screens

### Invoice CSV check
- States: start, checking, errors, success, empty file, header only, missing column, unreadable file, wrong file type, file too large
- Shows: AC-01, AC-02, AC-03, AC-10, AC-12, AC-13, AC-14

- **Start:** a title, one line saying that the file stays on this computer, a "Choose CSV file" button and a drop area. The result area below stays empty until a file is chosen.
- **Errors:** the summary (total rows, valid rows, rows with errors, one count per rule) above the error table.
- **Success:** the summary and `All <n> rows are valid.`
- **Other states:** each shows one message only.

## Examples

All examples use the header `invoice_number,vendor,date,net,vat,total`, unless the example says otherwise. Today's result is "no tool exists" for every example.

**AC-01 parsing**

| Input (after the header) | Action | Expected |
|---|---|---|
| `INV-1,"Globex, Inc.",2024-01-18,250.50,52.61,303.11` | validate | vendor `Globex, Inc.`; no errors |
| `INV-1,"Say ""hi""",2024-01-18,1.00,0.00,1.00` | validate | vendor `Say "hi"`; no errors |
| `INV-1,"Line one⏎line two",2024-01-18,1.00,0.00,1.00` ⏎ `INV-2,B,2024-01-18,1.00,0.00,1.00` | validate | 2 rows; INV-1 is row 2, INV-2 is row 4 (the line break inside the quotes ends line 3, A-05) |
| file starts with a BOM, has CRLF line endings, ends with CRLF, 1 valid row | validate | header found; total rows 1; no errors |
| `INV-1,"Acme,2024-01-18,1.00,0.00,1.00` (quote never closed) | validate | `The file could not be read: a quoted field that starts in row 2 is not closed.`; no rows checked |
| `INV-1,Acme,2024-01-18,1.00,0.00` (one value short) | validate | `Required field 'total' is empty.` (A-06) |
| `INV-1,Acme,2024-01-18,1.00,0.00,1.00,extra` (one value more) | validate | no errors; the extra value is ignored (A-06) |

**AC-02 header**

| Header | Expected |
|---|---|
| `invoice_number,vendor,date,net,vat,total` | rows are checked |
| `total,vat,net,date,vendor,invoice_number,notes` | rows are checked; `notes` is ignored |
| ` Invoice_Number , VENDOR ,date,net,vat,total` | rows are checked |
| `invoice_number,vendor,date,net,total` | `Missing required column(s): vat. No rows were checked.` |
| `invoice_number,vendor,date,net` | `Missing required column(s): vat, total. No rows were checked.` |
| `a,b,c` | `Missing required column(s): invoice_number, vendor, date, net, vat, total. No rows were checked.` |
| `invoice_number,vendor,date,net,vat,total,vendor` (a column twice) | rows are checked; the first `vendor` column is used (A-15) |

**AC-03 empty and header-only**

| File | Expected |
|---|---|
| 0 bytes | `The file is empty. Choose a CSV file with a header row and at least one invoice row.` |
| three blank lines | same as above |
| header only | `The file has a header row but no invoice rows.` |
| header followed by two blank lines | `The file has a header row but no invoice rows.` |
| `a,b,c` only (wrong header, no rows) | the missing-column error of AC-02 (the header check comes first) |

**AC-04 Required field**

| Row 2 | Expected |
|---|---|
| `INV-1,Acme,2024-01-15,100.00,21.00,121.00` | no error |
| `INV-1,,2024-01-15,100.00,21.00,121.00` | `Required field 'vendor' is empty.` |
| `INV-1,"  ",2024-01-15,100.00,21.00,121.00` | `Required field 'vendor' is empty.` (spaces only) |
| `,Acme,2024-01-15,100.00,21.00,` | `Required field 'invoice_number' is empty.`, then `Required field 'total' is empty.` |

**AC-05 Duplicate invoice number**

| Rows (row number: invoice_number) | Expected |
|---|---|
| 2: INV-1, 3: INV-2 | no error |
| 2: INV-1, 3: INV-1 | row 2: `Invoice number 'INV-1' also appears in row 3.`; row 3: `Invoice number 'INV-1' also appears in row 2.` |
| 2: INV-1, 4: INV-1, 7: INV-1 | row 2: `Invoice number 'INV-1' also appears in rows 4, 7.`; row 4: `... in rows 2, 7.`; row 7: `... in rows 2, 4.` |
| 2: INV-1, 3: inv-1 | no error (case-sensitive, A-08) |
| 2: ` INV-1`, 3: `INV-1 ` | both rows: duplicate (after trimming); the message shows `INV-1` |
| 2: empty, 3: empty | only `Required field` errors; no duplicate error |

**AC-06 Date format**

| date | Expected |
|---|---|
| `2024-01-15` | pass |
| `2024-02-29` | pass (leap year) |
| `2000-02-29` | pass (leap year, divisible by 400) |
| `1900-02-29` | `Date '1900-02-29' is not a valid date in YYYY-MM-DD format.` |
| `2023-02-29` | `Date '2023-02-29' is not a valid date in YYYY-MM-DD format.` |
| `2024-02-30` | `Date '2024-02-30' is not a valid date in YYYY-MM-DD format.` |
| `2024-04-31` | `Date '2024-04-31' is not a valid date in YYYY-MM-DD format.` |
| `2024-13-01` | `Date '2024-13-01' is not a valid date in YYYY-MM-DD format.` |
| `2024-00-10` | `Date '2024-00-10' is not a valid date in YYYY-MM-DD format.` |
| `2024-01-00` | `Date '2024-01-00' is not a valid date in YYYY-MM-DD format.` |
| `15/02/2024` | `Date '15/02/2024' is not a valid date in YYYY-MM-DD format.` |
| `2024-2-5` | `Date '2024-2-5' is not a valid date in YYYY-MM-DD format.` |
| `2024-01-15T10:00` | `Date '2024-01-15T10:00' is not a valid date in YYYY-MM-DD format.` |

**AC-07 Numeric value** (the same for `vat` and `total`, with the column name in the message)

| Value in `net` | Expected |
|---|---|
| `1250.50` | pass |
| `1250` | pass |
| `-100.00` | pass (credit note) |
| `abc` | `Value 'abc' in column 'net' is not a valid number.` |
| `"1,250.50"` (quoted) | `Value '1,250.50' in column 'net' is not a valid number.` (no thousands separator) |
| `"1250,50"` (quoted) | `Value '1250,50' in column 'net' is not a valid number.` (comma as decimal) |
| `1e3` | `Value '1e3' in column 'net' is not a valid number.` |
| `+5` | `Value '+5' in column 'net' is not a valid number.` |
| `.5` | `Value '.5' in column 'net' is not a valid number.` |
| `5.` | `Value '5.' in column 'net' is not a valid number.` |
| `- 5` | `Value '- 5' in column 'net' is not a valid number.` |

Credit note row: `INV-9,Acme,2024-02-25,-100.00,-21.00,-121.00` → no error.

**AC-08 Totals check**

| net, vat, total | Expected |
|---|---|
| `100.00, 21.00, 121.00` | pass |
| `100.00, 21.00, 121.01` | pass (difference 0.01) |
| `100.00, 21.00, 120.99` | pass (difference 0.01) |
| `100.00, 21.00, 121.02` | `net + vat = 121.00 but total is 121.02 (difference 0.02, allowed 0.01).` |
| `100.000, 21.000, 121.011` | `net + vat = 121.000 but total is 121.011 (difference 0.011, allowed 0.01).` |
| `0.10, 0.20, 0.30` | pass (no floating-point error) |
| `100, 21, 120` | `net + vat = 121.00 but total is 120.00 (difference 1.00, allowed 0.01).` |
| `1200.00, 252.00, 1500.00` | `net + vat = 1452.00 but total is 1500.00 (difference 48.00, allowed 0.01).` |
| `-100.00, -21.00, -121.00` | pass (credit note) |

**AC-09 several errors in one row**

| Row 2 | Expected errors, in order |
|---|---|
| `INV-12,,2024-13-01,100.00,21.00,` | `Required field 'vendor' is empty.`, `Required field 'total' is empty.`, `Date '2024-13-01' is not a valid date in YYYY-MM-DD format.`; no totals check |
| `INV-8,Wayne,2024-02-20,abc,21.00,121.00` | `Value 'abc' in column 'net' is not a valid number.`; no totals check |
| `INV-5,Acme,2024-02-30,x,21.00,999.00` | `Date '2024-02-30' is not a valid date in YYYY-MM-DD format.`, `Value 'x' in column 'net' is not a valid number.`; no totals check |
| `INV-6,Acme,2024-02-30,100.00,21.00,200.00` | `Date '2024-02-30' is not a valid date in YYYY-MM-DD format.`, `net + vat = 121.00 but total is 200.00 (difference 79.00, allowed 0.01).` |

**AC-10 summary, order and row numbers**

| File | Expected |
|---|---|
| header and 3 valid rows | total 3, valid 3, with errors 0, all five rule counts 0; `All 3 rows are valid.`; no table |
| header (line 1), valid row (line 2), blank line (line 3), row with an empty vendor (line 4) | total 2, valid 1, with errors 1; one error, at row 4 |
| one row with 3 errors and one valid row | total 2, valid 1, with errors 1; 3 errors in the table |

**AC-11 sample file** (`samples/sample-invoices.csv`: the work item's file, unchanged, with 14 rows)

Summary: total rows 14, valid rows 6, rows with errors 8. Errors per rule: Required field 3, Duplicate invoice number 2, Date format 3, Numeric value 1, Totals check 1.

| Row | Invoice number | Rule | Message |
|---|---|---|---|
| 5 | INV-1004 | Date format | `Date '2024-02-30' is not a valid date in YYYY-MM-DD format.` |
| 7 | INV-1006 | Required field | `Required field 'vendor' is empty.` |
| 8 | INV-1007 | Date format | `Date '15/02/2024' is not a valid date in YYYY-MM-DD format.` |
| 9 | INV-1008 | Numeric value | `Value 'abc' in column 'net' is not a valid number.` |
| 11 | INV-1010 | Duplicate invoice number | `Invoice number 'INV-1010' also appears in row 12.` |
| 12 | INV-1010 | Duplicate invoice number | `Invoice number 'INV-1010' also appears in row 11.` |
| 13 | INV-1011 | Totals check | `net + vat = 1452.00 but total is 1500.00 (difference 48.00, allowed 0.01).` |
| 14 | INV-1012 | Required field | `Required field 'vendor' is empty.` |
| 14 | INV-1012 | Required field | `Required field 'total' is empty.` |
| 14 | INV-1012 | Date format | `Date '2024-13-01' is not a valid date in YYYY-MM-DD format.` |

Rows 2, 3 (quoted `"Globex, Inc."`), 4, 6, 10 (a credit note with negative amounts) and 15 are valid.

**AC-12 file acceptance**

| Name, size | Expected |
|---|---|
| `invoices.csv`, 2 048 bytes | read and validated |
| `INVOICES.CSV`, 2 048 bytes | read and validated |
| `invoices.xlsx`, 2 048 bytes | `Only .csv files can be checked.` |
| `invoices.csv.txt`, 2 048 bytes | `Only .csv files can be checked.` |
| `invoices.csv`, 10 485 760 bytes | read and validated |
| `invoices.csv`, 10 485 761 bytes | `The file is larger than 10 MB and was not checked.` |

**AC-13 page** (manual check "page walk")

| Starting state | Action | Expected |
|---|---|---|
| start | choose `samples/sample-invoices.csv` | the summary of AC-11 above an error table of 10 rows |
| errors shown | drop a file of 3 valid rows | the previous table is gone; summary with total 3 and `All 3 rows are valid.` |
| start | choose a file with only the header | only `The file has a header row but no invoice rows.` |
| start | choose an empty file | only the empty-file message of AC-03 |
| start | choose a file with no `vat` column | only `Missing required column(s): vat. No rows were checked.` |
| start | drop `notes.txt` | only `Only .csv files can be checked.` |
| start | choose a file whose vendor is `<img src=x onerror=alert(1)>` and has no other error | the vendor shows as the text `<img src=x onerror=alert(1)>`; no alert appears (THR-01) |

**AC-14 local only** (manual check): check the sample file → the Network tab shows 0 requests after the page loaded; the Application tab shows no cookie and no localStorage, sessionStorage or IndexedDB entry.

**AC-15 tests**: run `dotnet test --nologo` on a fresh checkout → exit code 0 and every test passes, with no `npm` and no Node.js installed.

**AC-16 README**: a clean checkout, followed with only the README → the tool opens, the sample file gives the AC-11 result, and `dotnet test --nologo` passes.

## Non-functional requirements

- **NFR-01**: The logic script validates a generated file of 10 000 valid rows (about 600 KB) in under 2 s in the test run (check: a unit test that generates the rows and measures the time). The page shows the result of a 10 MB file in under 5 s in current Chrome on a standard laptop (check: manual "page walk" with a generated 10 MB file).
- **NFR-02**: After the page has loaded, it makes no network request and loads nothing from another origin (no CDN, no fonts, no analytics). Check: AC-14, plus a unit test that scans `index.html` and the page's script files. The scan finds no `fetch(`, `XMLHttpRequest`, `WebSocket`, `sendBeacon` or `import(`, and no `http://` or `https://` URL in a `src` or `href` attribute.
- **NFR-03**: The tool works in the current versions of Chrome, Edge and Firefox, both when `index.html` is opened from disk (`file://`) and from any static file server. It needs no build step and no server (check: manual "page walk" in each of the three browsers).
- **NFR-04**: The page meets these accessibility needs:
  - it works with the keyboard only: the file button is reached with Tab and opens the picker with Enter or Space, and the drop area is not the only way to choose a file;
  - the error table uses header cells (`<th>`);
  - status and result messages are in an `aria-live="polite"` region;
  - the browser's Lighthouse accessibility audit scores 100, with no failed check, on the start and errors states.

  Check: manual "accessibility check".
- **NFR-05**: Nothing from the file is stored: no cookie, localStorage, sessionStorage or IndexedDB, and reloading the page shows the start state. Check: AC-14, plus the NFR-02 source scan extended to `localStorage`, `sessionStorage`, `indexedDB` and `document.cookie`.
- **NFR-06**: The page uses no library and loads no file outside the repository, and the repository has no `package.json`. Packages are allowed only in the test projects (for example a test framework and an embedded JavaScript engine), and nothing from them is loaded by the page. Check: a unit test asserts that there is no `package.json` and that `index.html` loads only scripts and styles from the repository.

## Threats

- **THR-01**: a crafted CSV puts HTML or script into a value, for example the vendor `<img src=x onerror=alert(1)>`. If the page renders that value as HTML, the script runs in the user's browser (Tampering, Elevation of privilege; OWASP A05, ASVS V1/V3). → Every value from the file, and every message that contains one, is set as text (`textContent` or text nodes), never as HTML (check: the AC-13 "page walk" row with that vendor shows the text and no alert, and the NFR-02 source scan finds no `innerHTML`, `outerHTML`, `insertAdjacentHTML` or `document.write`).
- **THR-02**: invoice data (vendor names, amounts) leaves the user's computer through a network request or a third-party script (Information disclosure; OWASP A03, ASVS V14). → The page makes no network calls and loads no external scripts (check: AC-14, NFR-02).
- **THR-03**: a very large or malformed file freezes the browser tab (Denial of service; OWASP A06, ASVS V5). → Files above 10 MB, or not named `.csv`, are refused before they are read (AC-12). An unclosed quote ends parsing with a file error (AC-01). Parsing is one pass over the text (check: the AC-12 unit tests, the AC-01 unclosed-quote test, and NFR-01).

## AC coverage

Roadmap row: none. No system spec exists, so there is no table.

## Capability changes

### invoice-csv-validation

**Added**
- **ICV-01**: The tool checks an invoice CSV fully in the user's browser; the file is never sent anywhere and nothing from it is stored.
- **ICV-02**: The header must contain the columns `invoice_number`, `vendor`, `date`, `net`, `vat`, `total` (any order, case-insensitive, trimmed); extra columns are ignored; when any is missing, the tool shows one error naming the missing columns and checks no rows.
- **ICV-03**: Every required column must be non-empty in every row; each empty value is one `Required field` error.
- **ICV-04**: Rows that share a non-empty invoice number are each flagged as `Duplicate invoice number`, naming the other row numbers.
- **ICV-05**: `date` must be a real calendar date in `YYYY-MM-DD` format.
- **ICV-06**: `net`, `vat` and `total` must be numbers with a dot as decimal separator; negative values are allowed.
- **ICV-07**: `net + vat` must equal `total` within 0.01, checked only when all three are valid numbers.
- **ICV-08**: A row that breaks several rules reports all of them; an empty value reports only `Required field`.
- **ICV-09**: The result shows a summary (total rows, valid rows, rows with errors, error count per rule) and a table of errors (row number with the header as row 1, invoice number, rule, message), or a success message when there are no errors.
- **ICV-10**: An empty file and a file with only a header each show a friendly message instead of a result.
- **ICV-11**: The CSV is read as UTF-8, comma-separated, with RFC 4180 quoting (commas, doubled quotes and line breaks inside quotes), CRLF or LF line endings and an optional BOM; an unclosed quote is a file error.
- **ICV-12**: Only files named `.csv` of at most 10 MB are read.
- **ICV-13**: The validation logic is separate from the page and tested without a browser; the repository has a README and a sample CSV.

**Modified**
- none

**Removed**
- none

## Human checkpoints

- Before QA sign-off, a person runs these manual checks:
  - "page walk": AC-13, the manual part of NFR-01, and NFR-03 in Chrome, Edge and Firefox;
  - "local only": AC-14;
  - "accessibility check": NFR-04;
  - "README walk": AC-16.
- At the spec gate, the approver decides how this work item relates to the two earlier, unmerged work items for the same tool (A-14).

## Edge-case scan

- `lifecycle`: n/a, nothing is stored.
- `identity`: n/a for stored data. The duplicate rule inside one file is AC-05.
- `data-volume`: NFR-01, AC-12, A-09, A-11.
- `concurrency`: n/a, one user in one tab. A second file replaces the result (AC-13).
- `outside-calls`: n/a, the page makes none (NFR-02).
- `ui-states`: AC-03, AC-12, AC-13 and the Screens section.
- `accessibility`: NFR-04, A-12.
- `rate-limits`: n/a, there is no service to call.
- `observability`: A-13.
- `compliance`: NFR-02, NFR-05, THR-02.
- `terminology`: no glossary exists. The terms are defined above the criteria (A-03).

## Out of scope

- Exporting a corrected file, editing rows in the UI, currency handling, VAT-rate checks, other file formats (xlsx) and persistence. The work item names all of these as out of scope.
- A backend, authentication, hosting or deployment.
- Other delimiters (semicolon), other decimal separators and other encodings than UTF-8.
- Localization of the texts: the page is in English only (A-12).
- Paging, sorting or filtering of the error table.
- An automated browser (e2e) test suite.

## Sources

- Work item text "Mini mica building something" (task message).
- Sample file: `/factory-material/0001-sample-invoices-csv-whole.md` (source `sample-invoices.csv`, also at `/factory-work-item/files/sample-invoices.csv`).
- Repository `/workspace`: `README.md` (title only). Commit `bbb87a1` removed the `.gitignore`.
- `/specs/README.md` (title only). No system spec, roadmap, glossary, capability spec or contract exists.
- Earlier work items, both for the same tool and not merged (context source `work_items:levi9-demo/test-domain/milica-test-project`):
  - `novi-test-item/spec.md` and `novi-test-item/plan.md`;
  - `workitem-sa-standard-mini/spec.md` and `workitem-sa-standard-mini/plan.md`.

  Their rule names, messages and capability ids are reused here. Their plans record that the environment is .NET 8 with no Node.js (A-01).
- The build environment: `dotnet` 8.0.428 is installed and `node` is not.
- Skill `owasp-asvs` (THR-01 to THR-03).

## Assumptions

- **A-01**: The tool is plain HTML, CSS and JavaScript, with no framework and no build step. The validation logic is one plain JavaScript file. The page loads it with a classic `<script>` (no ES modules, so `file://` works). The tests run under the project's command `dotnet test --nologo`, and they load the same file into an embedded JavaScript engine. Why: the work item asks for a browser-only page with no runtime dependencies. The project's environment is .NET 8 with no Node.js, and the plans of both earlier specs had to make this change.
- **A-02**: The layout is `index.html`, the logic file, a page script, the test project(s) and `samples/sample-invoices.csv`. The planner picks the exact names. Why: common practice for a small static tool.
- **A-03**: Rule names and message texts are those of the criteria and examples, the same as in the earlier specs of this tool. Why: the work item asks for human-readable messages but gives no wording, and the tests need one exact text.
- **A-04**: Every value and header name is trimmed of surrounding spaces before the checks. A value of only spaces is empty. Messages show the trimmed value. Why: common practice for CSV exports.
- **A-05**: Row numbers count the lines of the file, with the header as line 1. Blank lines count but are not rows. A row whose quoted field spans several lines has the number of its first line, and the next row is numbered after its last line. Why: the work item says "as it appears in the file", and with this rule the number matches what a text editor shows.
- **A-06**: When a row has fewer values than the header, the missing ones are empty. Values beyond the header are ignored. Why: this fits "extra columns are ignored" and the required-field rule.
- **A-07**: The totals check compares the amounts as exact decimals (for example scaled integers made from the digits), not as binary floating-point numbers. Why: `0.1 + 0.2 !== 0.3` in JavaScript would flag valid rows.
- **A-08**: Duplicate invoice numbers compare the exact text after trimming, case-sensitive. Why: invoice numbers are identifiers.
- **A-09**: Only files whose names end in `.csv`, and of at most 10 MB, are read. Why: this guards the tab against freezing (THR-03), and 10 MB holds about 170 000 invoice rows, far more than a normal export.
- **A-10**: The file is decoded as UTF-8. Invalid bytes become the replacement character `�` and are checked like any other text. Why: the work item fixes UTF-8, and the browser's text decoder does this by default.
- **A-11**: The error table lists every error, without paging. Why: the project has no other lists to follow, and the 10 MB limit bounds the size.
- **A-12**: All texts are in English, with no localization. Why: the work item's texts and column names are English.
- **A-13**: The tool writes no logs and sends no telemetry; errors reach the user only on the page. Why: there is no backend, and invoice data must not leave the computer (US-3).
- **A-14**: This work item builds the tool on the current base branch, which holds only `README.md`. The earlier work items `novi-test-item` and `workitem-sa-standard-mini` specify the same tool and are not merged. If one of them merges first, the planner builds on its code. All three specs share the rule names, the messages and the capability ids ICV-01 to ICV-13. Why: the base branch has no code from them.
- **A-15**: When a required column name appears twice in the header, the first one is used. Why: common practice for CSV readers; the work item does not say.
