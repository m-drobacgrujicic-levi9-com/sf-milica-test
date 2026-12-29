# Tasks: e2e-tests-for-application

## Wave 1

### T1: Create the e2e test project and the page server, with its unit tests

New project tests/App.E2ETests/App.E2ETests.csproj (net8.0, IsTestProject, ImplicitUsings, Nullable; Microsoft.NET.Test.Sdk 17.8.0, xunit 2.5.3, xunit.runner.visualstudio 2.5.3, JunitXml.TestLogger 8.1.0 as in tests/App.Tests; Microsoft.Playwright pinned exactly to the current stable release with no known advisory (THR-02); <Using Include="Xunit"/>; link ..\App.Tests\RepoPaths.cs like tests/App.PerfTests does). Do NOT add it to App.sln (A-04): `dotnet test --nologo` in the root must still run only tests/App.Tests (AC-01). The project must build with no browser installed. New tests/App.E2ETests/PageServer.cs (namespace App.E2ETests, IDisposable/IAsyncDisposable): HttpListener on prefix http://127.0.0.1:<free port>/ (pick a free port, retry on conflict); constructor takes the root folder; exposes BaseUrl and the bound address. Rules (THR-01): only GET and HEAD, else 405; judge the RAW request target (Request.RawUrl, query stripped), percent-decode it, return 404 for any segment that is '..', empty, starts with '.', or holds a backslash; resolve Path.GetFullPath and require it under the root; serve only index.html, src/** and samples/** (all else 404, so /App.sln, /.git/config, /missing.js are 404); content types .html text/html, .js text/javascript, .css text/css, .csv text/csv, else application/octet-stream; body = the file's bytes. Link the same file into tests/App.Tests via <Compile Include="..\App.E2ETests\PageServer.cs" Link="PageServer.cs" /> so the AC-15 tests run in the tier 1 check. New tests/App.Tests/PageServerTests.cs: AC15_* tests over the spec's AC-15 table with RepoPaths.Root; GET of index.html, src/page.js, samples/sample-invoices.csv returns 200, the exact file bytes and the content type; the traversal requests /../App.sln and /%2e%2e/App.sln and /.git/config are sent as raw HTTP over TcpClient (HttpClient/Uri would normalise them) and answer 404; /missing.js 404; POST /index.html 405; the server's bound address is 127.0.0.1. No change to index.html, src/*, App.sln or tests/App.Tests/SourceScanTests.cs.

- Acceptance: AC-15, THR-01, THR-02, AC-01
- Files: `tests/App.E2ETests/App.E2ETests.csproj`, `tests/App.E2ETests/PageServer.cs`, `tests/App.Tests/App.Tests.csproj`, `tests/App.Tests/PageServerTests.cs`

## Wave 2

### T2: Browser harness with page-error, request and dialog guards and failure evidence, and the start-state test

New tests/App.E2ETests/E2EFixture.cs: [assembly: CollectionBehavior(DisableTestParallelization = true)]; an xUnit collection fixture (collection name "e2e") that creates Playwright, launches headless Chromium (no BypassCSP anywhere) and starts PageServer(RepoPaths.Root). A static LaunchChromiumAsync(IPlaywright) maps the missing-browser launch failure (PlaywrightException, 'Executable doesn't exist') to an exception whose message names `pwsh tests/App.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium` (AC-01). New tests/App.E2ETests/PageSession.cs: per test a new browser context and page with options (viewport, reducedMotion, extra init scripts); context/page default timeouts and Assertions default expect timeout 10 000 ms (NFR-03); guards (A-10): page.PageError, plus an init script listening to 'securitypolicyviolation' that reports through ExposeFunctionAsync; a request listener that records any URL whose origin is not the page server's (for a file:// page: any URL that is not a file:// URL under RepoPaths.Root) (AC-13); a dialog flag (dismiss the dialog). Tracing starts (screenshots, snapshots) at session start. RunAsync(Func<IPage,Task> body, [CallerMemberName] string name): deletes tests/App.E2ETests/TestResults/e2e/<name>/ first, runs the body, then fails on the first recorded page error or outside request (message names the URL); on any failure saves screenshot.png and stops tracing into trace.zip in that folder and rethrows; on success stops tracing without a path so the folder stays absent (AC-14). Helpers: GotoStartAsync() (BaseUrl + index.html), GotoFileUrlAsync() (file:// of RepoPaths index.html), ChooseFileAsync(path) (RunAndWaitForFileChooserAsync around a click on the label 'browse', then SetFilesAsync). New tests/App.E2ETests/StartPageTests.cs: AC02_start_state per the AC-02 table: title, h1, privacy line, drop zone texts, 'browse', limits text, #result empty with aria-live=polite; record responses: exactly /index.html, /src/page.css, /src/invoice-validator.js, /src/page.js with 200 and nothing else but an optional /favicon.ico; no page error. New tests/App.E2ETests/HarnessTests.cs: AC01_missing_chromium_names_install_command (a second Playwright instance created while PLAYWRIGHT_BROWSERS_PATH points to an empty temp folder, set and restored in the test; assert the mapped message contains 'playwright.ps1 install chromium'); AC13_request_to_other_host_fails (navigate to http://localhost:<port>/index.html inside RunAsync and assert it throws naming the URL); AC14_failure_leaves_screenshot_and_trace (a probe RunAsync whose body throws leaves screenshot.png and trace.zip under its name, then the test deletes them; a passing probe leaves no folder). New tests/App.E2ETests/E2ESourceScanTests.cs: NFR03_no_fixed_sleeps_or_long_timeouts scans the project's .cs files (RepoPaths) for Thread.Sleep, Task.Delay, WaitForTimeoutAsync and numeric timeouts above 10000; exclude the scan file's own token list. Every e2e test class is in collection "e2e" and uses RunAsync.

- Acceptance: AC-01, AC-02, AC-13, AC-14, NFR-03
- Files: `tests/App.E2ETests/E2EFixture.cs`, `tests/App.E2ETests/PageSession.cs`, `tests/App.E2ETests/StartPageTests.cs`, `tests/App.E2ETests/HarnessTests.cs`, `tests/App.E2ETests/E2ESourceScanTests.cs`
- After: T1

## Wave 3

### T3: Shared test files and result checks, with the sample, success, replace and from-disk flows

New tests/App.E2ETests/TestFiles.cs (IDisposable, one temp folder per test, deleted on Dispose; made-up values only, A-09): Text(name, content) and Bytes(name, byte[]) writers; ThreeValid(name = "valid.csv") with header invoice_number,vendor,date,net,vat,total and rows INV-1/INV-2/INV-3, Vendor A/B/C, 2024-01-15, 100.00,21.00,121.00; TotalsBreaking(rows) where every row has net + vat != total; TotalsBreakingOfSize(minBytes, maxBytes) that fills rows until the size lies in the range; Sample => RepoPaths.File("samples","sample-invoices.csv"). New tests/App.E2ETests/ResultExpect.cs (Playwright Expect assertions only): SampleAsync(page) checks tiles Total rows 14, Valid rows 6, Rows with errors 8; five .rule-chip in rule order (Required field 3, Duplicate invoice number 2, Date format 3, Numeric value 1, Totals check 1); one table with th Row, Invoice number, Rule, Message and exactly the 10 body rows of the AC-03 example table in order, the rule inside .rule-badge. ValidAsync(page, n) checks n / n / 0, five chips with 0, one .banner-success 'All n rows are valid.', no table. New tests/App.E2ETests/ResultFlowTests.cs: AC03_sample_through_browse; AC06_three_valid_file and AC06_upper_case_extension (UPPER.CSV); AC07_valid_replaces_sample (no table, no tile 14), AC07_text_file_replaces_valid (only the .message-error 'Only .csv files can be checked.'), AC07_same_sample_twice. New tests/App.E2ETests/FromDiskTests.cs: AC12_file_url_shows_sample_result (GotoFileUrlAsync, choose the sample, SampleAsync, no page error, AC-13 file:// rule). If AC-12 fails in a real browser, report it as a page defect (spec risk 1); do not change the page or weaken the test. Use PageSession/E2EFixture from T2; no second helper.

- Acceptance: AC-03, AC-06, AC-07, AC-12, AC-13
- Files: `tests/App.E2ETests/TestFiles.cs`, `tests/App.E2ETests/ResultExpect.cs`, `tests/App.E2ETests/ResultFlowTests.cs`, `tests/App.E2ETests/FromDiskTests.cs`
- After: T2

## Wave 4

### T4: Drag and drop and keyboard flows

New tests/App.E2ETests/DropZoneTests.cs: build a DataTransfer in the page (EvaluateHandleAsync: new DataTransfer(), items.add(new File([text], 'sample-invoices.csv', {type:'text/csv'})) with the sample's text read in C#); AC04_drag_over_and_leave: dispatch dragenter + dragover on #drop-area -> class 'over' and computed background-color rgb(230, 240, 251); dragleave -> class gone; AC04_drop_sample: dragover then drop -> class gone and ResultExpect.SampleAsync; AC04_drop_empty_transfer: drop with an empty DataTransfer -> #result stays empty. New tests/App.E2ETests/KeyboardTests.cs: AC09_tab_enter_opens_picker: from the start state press Tab once -> document.activeElement.id is 'file-input' and the label 'browse' computed outline is 3px solid rgb(11, 79, 156); Enter inside RunAndWaitForFileChooserAsync -> choose the sample -> SampleAsync; AC09_space_opens_picker. Use PageSession, TestFiles and ResultExpect from T2/T3.

- Acceptance: AC-04, AC-09
- Files: `tests/App.E2ETests/DropZoneTests.cs`, `tests/App.E2ETests/KeyboardTests.cs`
- After: T3

### T5: File error flows and the crafted CSV

New tests/App.E2ETests/FileErrorTests.cs: AC05_file_errors theory over the six rows of the AC-05 example table (notes.txt 'hello'; big.csv of exactly 10 485 761 bytes of valid rows via TestFiles; empty.csv 0 bytes; header.csv; missing.csv; quote.csv with the exact contents of the table), each chosen through the browse button: #result holds exactly one .message-error containing an svg and the exact message, and no .tile, .rule-chip or table. New tests/App.E2ETests/CraftedCsvTests.cs: AC11_crafted_vendor_stays_text with the header and row 2 `INV-1,<img src=x onerror=alert(1)>,,100.00,21.00,121.00`: no img in #result, the dialog flag of PageSession stays false, the table row shows 2, INV-1, Required field, `Required field 'date' is empty.`, and no page error (THR-03). Use TestFiles and PageSession; no second file helper.

- Acceptance: AC-05, AC-11, THR-03
- Files: `tests/App.E2ETests/FileErrorTests.cs`, `tests/App.E2ETests/CraftedCsvTests.cs`
- After: T3

### T6: Checking state with a held read, reduced motion and out-of-order reads

New tests/App.E2ETests/CheckingStateTests.cs. The held read (A-06) is a test-only init script kept as a C# string constant in this file (no csproj change): it wraps FileReader.prototype.readAsText so that each call waits until window.__releaseRead(fileName) is called, then runs the original read; without the script reads are normal. AC08_spinner_while_reading: choose the sample with the read held -> exactly one .spinner with aria-hidden=true, visible text 'Checking file…', computed animation-name 'spin'; release -> ResultExpect.SampleAsync. AC08_reduced_motion_spinner_does_not_turn: session with ReducedMotion.Reduce -> spinner shown, animation-name 'none'. AC08_latest_file_wins: hold both, choose the sample (A) then the 3-valid file (B), release B then A -> only ResultExpect.ValidAsync(page, 3) shows (wait for the A release to be processed with an auto-waiting expectation, no sleep).

- Acceptance: AC-08
- Files: `tests/App.E2ETests/CheckingStateTests.cs`
- After: T3

### T7: Sticky header, 360 px layout and the 10 MB timing

New tests/App.E2ETests/LayoutTests.cs: AC10_sticky_header: viewport 1280x600, TestFiles.TotalsBreaking(200), scroll .table-wrap to its bottom (scrollTop = scrollHeight) -> |thead tr top - .table-wrap top| <= 1 px and window.scrollY == 0; AC10_no_horizontal_scroll_at_360: viewport 360x740, the sample -> documentElement.scrollWidth <= clientWidth and every .tile right edge <= 360. New tests/App.E2ETests/LargeFileTests.cs: NFR01_ten_mb_file_under_5_s: TestFiles.TotalsBreakingOfSize(10_400_001, 10_485_760); Stopwatch from just before SetFilesAsync to the auto-waited visible .table-wrap; assert < 5 s. This timing test is only in the e2e command, never in `dotnet test --nologo`.

- Acceptance: AC-10, NFR-01
- Files: `tests/App.E2ETests/LayoutTests.cs`, `tests/App.E2ETests/LargeFileTests.cs`
- After: T3

## Wave 5

### T8: README: run the e2e tests, and the shorter manual checks

Update README.md (A-05, A-07): a new section 'Run the e2e tests' that names the one-time install (`dotnet build tests/App.E2ETests` then `pwsh tests/App.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium`, network access needed once), the run command `dotnet test tests/App.E2ETests --nologo` (not part of the root `dotnet test --nologo`), the failure folder `tests/App.E2ETests/TestResults/e2e/<test name>/` with screenshot.png and trace.zip (AC-14), the page server on 127.0.0.1 only, and the flows covered (start, browse, drop, file errors, success, errors, second file, keyboard, 360 px, sticky header, reduced motion, 10 MB, crafted CSV, opened from disk) using the words drop zone, browse button, tile, rule chip, rule badge, sample, page error (A-11). Shorten 'Before a release' to what stays manual (Edge and Firefox look, 200 % zoom, screen reader, Lighthouse; HC-02) and point to the suite for the rest. Add tests/App.E2ETests to 'File layout'. Run the whole suite once and record the duration that `dotnet test tests/App.E2ETests --nologo` prints (NFR-02: under 3 minutes) in the task report.

- Acceptance: NFR-02, AC-01, AC-14
- Files: `README.md`
- After: T4, T5, T6, T7
