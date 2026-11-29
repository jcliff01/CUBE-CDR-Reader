# CUBE CDR Reader

CUBE CDR Reader opens the call records (CDRs) that a Cisco Unified Border Element (CUBE) writes, and shows them as a table you can sort and filter. Use it to answer questions like "which calls to this number failed yesterday?" without reading raw log files. It only reads your files and never changes them.

![CUBE CDR Reader showing the 48 made-up calls in the sample file, with the filter boxes above the table](docs/screenshot.png)

![Runs on Windows, macOS and Linux](https://img.shields.io/badge/runs%20on-Windows%20%7C%20macOS%20%7C%20Linux-blue)

## Download and run

Get the file for your computer from the [latest release](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest). Each one has everything included; there is nothing else to install.

| Computer | Download |
| --- | --- |
| Windows 10 or 11 (most PCs) | [CUBE-CDR-Reader-Win-x64.exe](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest/download/CUBE-CDR-Reader-Win-x64.exe) |
| Windows on ARM (Surface Pro X, Copilot+ PCs) | [CUBE-CDR-Reader-Win-arm64.exe](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest/download/CUBE-CDR-Reader-Win-arm64.exe) |
| Mac with Apple silicon (M1 or later) | [CUBE-CDR-Reader-macOS-AppleSilicon.zip](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest/download/CUBE-CDR-Reader-macOS-AppleSilicon.zip) |
| Intel Mac | [CUBE-CDR-Reader-macOS-Intel.zip](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest/download/CUBE-CDR-Reader-macOS-Intel.zip) |
| Linux (x64) | [CUBE-CDR-Reader-Linux-x64.tar.gz](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest/download/CUBE-CDR-Reader-Linux-x64.tar.gz) |
| Linux (ARM, such as Raspberry Pi 4 or 5) | [CUBE-CDR-Reader-Linux-arm64.tar.gz](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest/download/CUBE-CDR-Reader-Linux-arm64.tar.gz) |

**Windows:** double-click the .exe. If Windows shows **"Windows protected your PC"**, click **More info**, then **Run anyway**. The program isn't code-signed, so Windows doesn't recognize the publisher.

**Mac:** double-click the zip to unzip it, then drag **CUBE CDR Reader** into Applications. The first time, right-click it and choose **Open**, then **Open** again. The app isn't notarized by Apple, so macOS asks once. If it still says the app "is damaged", run `xattr -dr com.apple.quarantine "/Applications/CUBE CDR Reader.app"` in Terminal.

**Linux:** unpack it and run the program:

```sh
tar -xzf CUBE-CDR-Reader-Linux-x64.tar.gz
./CUBE-CDR-Reader/CUBE-CDR-Reader
```

It needs a desktop session (X11, or Wayland with XWayland), which every desktop Linux has.

Then click **Open log file…** to open one file, or **Open folder…** to open every record file in a folder. You can also drag a file or folder onto the window, or give it as the first argument on the command line.

**Older or locked-down Windows PC?** The original portable version is a 43 KB program that also runs without anything installed. It has fewer filters. Download `CUBE-CDR-Reader-Portable-C.exe` from the [latest release](https://github.com/jcliff01/CUBE-CDR-Reader/releases/latest), or see [`legacy/c-portable`](legacy/c-portable) for the program and its source code.

## Try it with the sample file

The file [`samples/sample-cdrs.csv`](samples/sample-cdrs.csv) holds 48 made-up calls (every number and address is invented). Download it, then open it with **Open log file…**, or drag it onto the window. The picture above shows that file.

## Which files it reads

- The CUBE's file-accounting records, in either the detailed or the compact format (the files have no header row).
- CSV exports with column names such as `h323-setup-time`, `clid`, `dnis` and `duration-seconds`.

When you open a folder, it reads the files directly in that folder, not in subfolders: files ending in `.csv`, `.cdr`, `.log` or `.txt`, files with no extension, and files ending in a number. It loads up to 250,000 records. The status bar at the bottom shows how many lines it skipped and any files it couldn't read.

One call can have several records, one for each call leg.

## Filtering

There are twelve filters: setup time from and through, minimum and maximum duration, calling number, called number, codec, cause code, who disconnected, remote signaling IP, call ID, and whether the call was forwarded.

1. Fill in the filters you want. Leave the others empty.
2. Click **Apply filters**. A record is shown only if it matches every filter you filled in.
3. Click **Clear filters** to show everything again.

Type setup times as `2026-11-17 09:00:00`. A date alone (`2026-11-17`) covers that whole day, and a time to the minute (`2026-11-17 09:05`) covers that whole minute. Press **Enter** in any filter box to apply.

Text filters match part of a value and ignore upper and lower case: `555` finds `+15551234`. Click a column heading to sort by it, and again to reverse.

## Saving and copying results

- **Export to CSV…** saves the rows currently shown (after filtering and sorting) as a CSV file that opens in Excel.
- Select rows and press **Ctrl+C** (**Cmd+C** on a Mac) to copy them, with column headings, ready to paste into a spreadsheet. **Ctrl+A** (**Cmd+A**) selects every row shown. Right-click the table for the same options.

Durations come from the record's duration in seconds when it has one. Otherwise the reader works them out from the connect and disconnect times. Setup-time filters use the CUBE's own clock.

## Troubleshooting

| What you see | What to do |
| --- | --- |
| Windows won't open the program | Click **More info**, then **Run anyway**. Some company PCs block unsigned programs; ask IT to allow it. |
| The Mac says it can't open the app | Right-click it, choose **Open**, then **Open** again. See the Mac notes above. |
| Fewer rows than you expected | Check the skipped-line count in the status bar. Lines that aren't call records are skipped on purpose. |
| A file is listed as an error | Another program may be holding it locked, or you don't have permission to read it. |
| Stops at 250,000 records | Open a smaller folder, or fewer days of files. |

## Sharing examples

Call records hold phone numbers and network addresses. Before attaching records to a bug report, replace the calling and called numbers, IP addresses and call IDs with made-up values. Say which version you used and which record format the file is in.

## Build it yourself (developers)

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows, macOS or Linux.

| Folder | What it is |
| --- | --- |
| `src/CubeCdrReader.Core` | Reading, parsing, sorting, filtering and CSV export. |
| `src/CubeCdrReader` | The desktop app, built with [Avalonia](https://avaloniaui.net/) so it runs on all three systems. |
| `tests/CubeCdrReader.Tests` | Tests for the core library. |
| `tests/CubeCdrReader.UiTests` | Opens the real window without a screen and checks loading, filtering, sorting and selection. |
| `legacy/c-portable` | The original portable C version (Windows only). |

Run it and the tests:

```sh
dotnet run --project src/CubeCdrReader -- samples/sample-cdrs.csv
dotnet test tests/CubeCdrReader.Tests
dotnet test tests/CubeCdrReader.UiTests
```

Build a download like the release ones (in bash; on Windows use Git Bash). Build macOS downloads on a Mac, because Apple silicon only runs signed programs and .NET signs them there:

```sh
.github/package.sh win-x64 dist     # or win-arm64, osx-arm64, osx-x64, linux-x64, linux-arm64
```

**To publish a release:** set `<Version>` in `Directory.Build.props`, add a section to [CHANGELOG.md](CHANGELOG.md), then push a matching tag such as `v1.1.0`. The **Release** workflow tests and builds every download on its own system, then attaches them, the portable C version and SHA-256 checksums to a release of the same name.

Format reference: [Cisco IOS Voice Gateway CDR accounting](https://www.cisco.com/c/en/us/td/docs/ios/voice/cdr/developer/manual/cdrdev.pdf).

## License

[MIT](LICENSE).
