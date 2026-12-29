---
code:
  levi9-demo/test-domain/milica-test-project:
    sources: [index.html, src/page.css, src/page.js, tests/App.Tests/PageStyleTests.cs, tests/App.Tests/PageRenderTests.cs, tests/App.Tests/PageHarnessTests.cs, tests/App.Tests/SourceScanTests.cs]
    based_on: 50f19981e01d1d88a11c15909c4e79e7d4fb3fb8
---

# page-layout

The look and layout of the Invoice CSV checker page: the card, the drop zone, the states, the summary and the error
table, and the accessibility and safety limits that a change of look must keep.

## Requirements

- **PL-01**: The page shows its content in a white card on a soft background, with a header of an inline icon, the
  title `Invoice CSV checker` and the privacy line; icons are inline SVG and fonts are the system ones.
- **PL-02**: The page has one drop zone that takes a dropped file, shows a highlighted look while a file is dragged over
  it, and holds the orange browse button for the file picker, with the limits `.csv files only, up to 10 MB` under it.
- **PL-03**: While a file is read the page shows a spinner and `Checking file…`; a file error shows in an error style
  with an icon; a file with no errors shows a green success banner with an icon.
- **PL-04**: The summary shows tiles for total rows, valid rows (green) and rows with errors (red), and one chip per
  rule with its error count, in rule order.
- **PL-05**: The error table has zebra rows, a sticky header and rule badges that show the rule name as text, and it
  scrolls inside its own box on narrow screens.
- **PL-06**: The page meets WCAG AA contrast (text 4.5:1, focus outline 3:1), works with the keyboard only and shows no
  animation or transition when the user prefers reduced motion.
- **PL-07**: A change of the page's look loads nothing from another site, keeps the Content-Security-Policy and does not
  change the checking results.
