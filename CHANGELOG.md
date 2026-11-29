# Changelog

## 1.1.0

- **Runs on Windows, macOS and Linux.** The window is rebuilt with Avalonia and keeps every feature. Downloads for Windows (x64 and ARM), macOS (Apple silicon and Intel, as an app) and Linux (x64 and ARM).
- Setup-time filters are typed, for example `2026-11-17 09:00:00`. A date alone covers the whole day. Press Enter in any filter box to apply.
- Filter mistakes show next to the buttons instead of in a pop-up.
- Clicking a column heading again reverses the sort; an arrow shows which column is sorted.
- **Export to CSV:** save the records currently shown, after filtering and sorting.
- **Copy rows:** select rows and press Ctrl+C (or right-click) to paste them into a spreadsheet, with headings. Ctrl+A selects every row shown.
- Drag a file or folder onto the window to open it.
- The version number shows in the title bar.
- An unexpected error while reading files shows a message instead of closing the program.
- Open a file or folder given on the command line, or dropped onto the program.
- Added a made-up sample file, `samples/sample-cdrs.csv`.
- Releases now include the original portable C version and SHA-256 checksums. The download link always points to the latest release.
- For developers: the parser is a separate library with automated tests, the window has headless tests, and every pull request tests and packages the app on Windows, macOS and Linux.

## 1.0.0

- Windows app with twelve filters, replacing the original C reader.
