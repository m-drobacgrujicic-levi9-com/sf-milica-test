# Plan: End-to-end browser tests for the Invoice CSV checker (e2e-tests-for-application)

> **Stack note for the plan gate.** The always-on skill `foundation-web` expects React, Vite, npm and Playwright for
> Node in `e2e/`. This project is a static, build-free page in the `dotnet` environment with no Node.js (the same
> call as the plans of `mini-mica-building-something` and `modernize-application`). The spec chooses Playwright for
> .NET with xUnit (A-01), so the e2e folder is the test project `tests/App.E2ETests`.
>
> **Tier 2 check.** The project has no e2e command yet. This plan adds `dotnet test tests/App.E2ETests --nologo` as
> the e2e command (a tier 2 check). It needs Chromium, installed once (HC-01, A-03). The tier 1 check
> `dotnet test --nologo` still runs only `tests/App.Tests`, because `App.sln` does not change (A-04).

## Summary
This work item adds one new xUnit project, `tests/App.E2ETests`. It drives the real page in headless Chromium through
every flow in the spec. It also adds a small static page server on `127.0.0.1` and a README section. `index.html`,
`src/*` and `App.sln` do not change. The work comes in five waves:
1. The project and the page server, with the server's unit tests (AC-15).
2. The harness: the browser, the page error, request and dialog guards, and the failure evidence (AC-01, AC-02, AC-13, AC-14, NFR-03).
3. The shared test files and result checks, with the first flows (AC-03, AC-06, AC-07, AC-12).
4. The other flows, in parallel.
5. The README and the suite timing (NFR-02).

## Approach
- **Project** `tests/App.E2ETests/App.E2ETests.csproj`: net8.0 and xUnit. It uses the same package versions as
  `tests/App.Tests` (`Microsoft.NET.Test.Sdk` 17.8.0, `xunit` and `xunit.runner.visualstudio` 2.5.3,
  `JunitXml.TestLogger` 8.1.0), plus `Microsoft.Playwright`. Like `tests/App.PerfTests`, it links
  `..\App.Tests\RepoPaths.cs` to find the repository root and stays out of `App.sln`.
- **Page server** `tests/App.E2ETests/PageServer.cs`: built on `HttpListener`, with no new package (A-08). It listens
  on `http://127.0.0.1:<free port>/`. It answers only `GET` and `HEAD`, and every other method gets 405. It works from
  the **raw** request target (`RawUrl`), because .NET's `Uri` and `HttpClient` would fold `/../` and `%2e%2e` away.
  It decodes the path, and a `..` segment, an empty or dot-prefixed segment, or a backslash gets 404. The resolved full
  path must stay under the root it was given. It serves only `index.html`, `src/**` and `samples/**`; everything else
  gets 404, so `/App.sln` is 404 too. Content types: `.html` `text/html`, `.js` `text/javascript`, `.css` `text/css`,
  `.csv` `text/csv` (THR-01).
  - The file is **linked** into `tests/App.Tests` with `<Compile Include="..\App.E2ETests\PageServer.cs" Link=…>`, the
    same pattern PerfTests uses for `JsValidator.cs`. That way the AC-15 unit tests run in the tier 1 check without a
    browser, and only one server exists.
- **Harness** (wave 2), used by every e2e test:
  - `E2EFixture`: one Playwright instance, one headless Chromium and one page server for the whole run. Tests run one
    at a time (`CollectionBehavior(DisableTestParallelization = true)`). When Chromium is missing, the launch error
    names `pwsh tests/App.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium` (AC-01).
  - `PageSession`: one browser context and page per test. Options cover the viewport, reduced motion and init
    scripts. The default timeouts and the default expect timeout are 10 s (NFR-03), and CSP is not bypassed. It adds
    these guards:
    - **Page errors**: `pageerror`, plus a `securitypolicyviolation` listener that reports through an exposed function (A-10).
    - **Requests**: a listener that records any request outside the page server's origin. For a `file://` page, it
      records any URL outside the repository (AC-13).
    - **Dialogs**: a flag that is set when a dialog opens.
    - **Evidence**: tracing starts with each test. `RunAsync(body, [CallerMemberName] name)` runs the test body and
      checks the guards. On a failure it writes `screenshot.png` and `trace.zip` to
      `tests/App.E2ETests/TestResults/e2e/<name>/` (`RepoPaths`) and then throws again. A passing test leaves that
      folder absent (AC-14). The repository's `.gitignore` already ignores `[Tt]est[Rr]esult*/`.
    - **File choice**: a `ChooseFileAsync(path)` helper clicks the browse button and handles the file chooser.
- **Shared test data and checks** (wave 3; later tests call them and never write their own):
  - `TestFiles`: a temp folder per test that is deleted afterwards. It makes the 3-valid file, text files, N
    Totals-breaking rows, and a Totals-breaking file of an exact size or a size range, all with made-up values (A-09).
  - `ResultExpect`: `SampleAsync` checks the AC-03 tiles, chips and the 10-row table. `ValidAsync` checks
    3 / 3 / 0, the zero chips and the banner.
- **Held read** (AC-08, A-06): a test-only init script, kept as a C# string in the test file. It wraps
  `FileReader.prototype.readAsText` and holds each read by file name until `window.__releaseRead(name)` is called.
- Reuse: `RepoPaths` (repository root), the `tests/App.PerfTests` pattern for a separate project, and the exact
  texts of `src/page.js` and `src/invoice-validator.js`. No change to `tests/App.Tests/SourceScanTests.cs`: it keeps
  proving that there is no `package.json` and no import in `src` (THR-02).

## New dependencies
- `Microsoft.Playwright`: the current stable release at build time, pinned exactly, in `tests/App.E2ETests` only. It
  must have no known advisory, and the runner's osv-scanner checks this (THR-02). The page project has no browser
  driver, and .NET's own libraries cannot drive Chromium. Chromium is downloaded once, outside the build (A-03, HC-01).

## Test approach
Tier 1: `dotnet test --nologo` (App.Tests). E2E (tier 2): `dotnet test tests/App.E2ETests --nologo`.

| Id | Test |
|---|---|
| AC-15 | `tests/App.Tests/PageServerTests.cs`: `AC15_*` theories over the spec's table. The traversal requests go over a raw `TcpClient`, so the client cannot normalise the path. It also checks that the bound address is `127.0.0.1`. |
| AC-01 | `HarnessTests.AC01_missing_chromium_names_install_command`: a second Playwright instance with `PLAYWRIGHT_BROWSERS_PATH` set to an empty temp folder (set and restored inside the test). The launch fails, and the message contains `playwright.ps1 install chromium`. The whole suite passing is the rest of AC-01. `App.sln` is unchanged, which keeps the root run the same. |
| AC-02 | `StartPageTests.AC02_start_state` |
| AC-13 | The guard in every test. `HarnessTests.AC13_request_to_other_host_fails` proves the guard: it navigates to `http://localhost:<port>/` (no outside network) and expects the guard to fail. |
| AC-14 | `HarnessTests.AC14_failure_leaves_screenshot_and_trace`: a probe body that fails leaves both files, which the test then deletes. A probe that passes leaves none. |
| NFR-03 | `E2ESourceScanTests.NFR03_no_fixed_sleeps_or_long_timeouts`: no `Thread.Sleep`, `Task.Delay` or `WaitForTimeoutAsync`, and no timeout literal above 10 000 in the project's `.cs` files. |
| AC-03, AC-06, AC-07 | `ResultFlowTests`: `AC03_sample_through_browse`, `AC06_three_valid_file` (with `UPPER.CSV` too), `AC07_*` |
| AC-12 | `FromDiskTests.AC12_file_url_shows_sample_result` |
| AC-04 | `DropZoneTests.AC04_*`: `DataTransfer` built in the page from the sample's text, then `DispatchEventAsync`. Includes the empty `DataTransfer` case. |
| AC-09 | `KeyboardTests.AC09_*` |
| AC-05 | `FileErrorTests.AC05_file_errors` (a theory over the six rows; `big.csv` is 10 485 761 bytes in the temp folder) |
| AC-11, THR-03 | `CraftedCsvTests.AC11_crafted_vendor_stays_text` |
| AC-08 | `CheckingStateTests.AC08_*`: held read, reduced motion, and B released before A |
| AC-10 | `LayoutTests.AC10_sticky_header` (1280 × 600) and `AC10_no_horizontal_scroll_at_360` |
| NFR-01 | `LargeFileTests.NFR01_ten_mb_file_under_5_s`: 10 400 000 to 10 485 760 bytes; a stopwatch from the file choice to `.table-wrap` visible |
| NFR-02 | The duration printed by the e2e command, recorded in the T9 report and the README |
| THR-01 | AC-15 |
| THR-02 | T1 (pinned package in the test project only) and the unchanged `SourceScanTests` |

The timing test (NFR-01) runs only in the e2e command, never in `dotnet test --nologo`.

## Risks and assumptions
- **AC-12 may fail for real.** The CSP `script-src 'self'` on `file://` is unproven in Chromium. Wave 3 runs this
  test early. If it fails, the spec says it is a defect of the page: the build reports it, and the fix is a follow-up
  work item. The test is not weakened.
- **The checks machine needs Chromium (HC-01).** Without it, the e2e command fails with the install message.
- **Timing.** NFR-01 (5 s) and NFR-02 (3 min) depend on the test machine.
- **Assumption: Playwright launch errors.** Playwright for .NET reports a missing browser as a `PlaywrightException`
  whose message contains "Executable doesn't exist". The fixture maps that error to the README's command. If the text
  differs, the implementer maps any launch failure.
- **Assumption: init scripts bypass the CSP.** `AddInitScriptAsync` and `ExposeFunctionAsync` scripts run despite the
  page's CSP, because they are injected by the browser protocol, not by the page.

## Patterns used
- A separate test project outside `App.sln`, run with its own command, with shared test files linked by `<Compile Link>`:
  `tests/App.PerfTests/App.PerfTests.csproj`.
- The repository root from `RepoPaths`: `tests/App.Tests/RepoPaths.cs`.
- Test names start with the AC id: `tests/App.Tests/SourceScanTests.cs`.
- New: Playwright for .NET as the browser driver (A-01). `docs/architecture.md` does not exist yet, so there is no
  Patterns table to follow.

## Risk
Low. The change adds only a test project and a README section. The page, its scripts and the default test run do not
change, so users cannot be affected. The one new package is used only by the test project.

## How to undo
Revert the pull request. That removes `tests/App.E2ETests`, `tests/App.Tests/PageServerTests.cs`, the link in
`tests/App.Tests/App.Tests.csproj` and the README section. No data or migration is involved. The Chromium download on
a machine can stay, or a person can delete it from the Playwright cache folder.
