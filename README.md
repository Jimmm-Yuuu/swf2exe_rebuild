# swf2exe_rebuild

**English** | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md)

Pack a Flash (SWF) movie into a standalone Windows EXE. The UI is a hand-drawn modern WinForms front end with drag and drop, Chinese path support, three interface languages and light/dark themes. Conversion logic matches the legacy `sWf2eXe.exe` byte for byte.

This project is a rewrite of `sWf2eXe.exe`. The original is **Trong SWF to EXE Converter** (credited to Trong® Corporation; the site `wWw.Trong.Tk` is no longer reachable). Original file metadata: name `sWf2eXe.exe`, description `SWF to EXE Converter`, Vietnamese UI, copyright © Trong® Corporation. The rewrite keeps the output format and workflow; the UI, code and interactions are written from scratch.

## Features

- Drop SWF files or folders anywhere on the window, including multiple items at once.
- The system `IFileOpenDialog` is used for file picking, with multi-select, recent folder, Chinese paths and long paths.
- Folder input collects subfolders recursively by default; the option can be turned off. A hint is shown when a folder contains no SWF files.
- Each list row shows three lines: file name, `From` source path and `To` target path, plus size, status and a per-row × remove button. Multi-select, context menu, double-click to reveal, Ctrl+A and Delete are supported. Target paths refresh immediately when the output folder changes.
- The status line shows how many files are still pending.
- Hover tips explain the folder option, clear button, recursion, name conflict policy and built-in kernels.
- Name conflicts default to automatic numbering (first item), and can also ask every time, overwrite or skip, with an “apply to all” option.
- Flash Player 32.0 and 11.4 are built in: both are embedded in `swf2exe_rebuild.exe` as resources. The selector lists only these two; no player is discovered in the program folder or `Lib`. Legacy settings paths `Lib\SA.exe` and `Lib\flashplayer_sa.exe` map to 11.4 and 32.0 respectively, so no duplicate entries appear.
- Conversion runs on a background thread, updates per-file status and total progress, and can be cancelled. Files are written via a temporary file, so a failed conversion never leaves a partial EXE.
- Interface languages: Simplified Chinese, Traditional Chinese and English. The theme button shows the mode it will switch to (for example “Dark mode” while light is active); Ctrl+T works too. The choice is saved immediately and restored on the next start.
- Layout from top to bottom: title with kernel, language, theme and About → file actions with subfolder and conflict options → input list (may be empty) → pending count and progress → output folder and Convert button on one row.
- The About window has six sections: overview, output format, kernel differences (11.4 vs 32.0 and when to choose which), file locations, shortcuts, and about this project (origin and original author).
- Settings live in `%LOCALAPPDATA%\SwfToExe\settings.ini` (language, theme, output folder, kernel, recursion, conflict policy, last folder).
- A command-line mode converts in bulk for scripts.

## Requirements

Windows 10 or 11 with .NET Framework 4.8 (included with the system). No .NET SDK is required to build.

## Build

```bat
swf2exe_rebuild\build.cmd
```

The script calls `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, embeds the two kernels from `kernels\` as resources, and produces `swf2exe_rebuild.exe` (about 24.5 MB). On first start or conversion the kernels are extracted and verified into `%LOCALAPPDATA%\SwfToExe\kernels`.

## Test

```bat
swf2exe_rebuild\run-tests.cmd
```

Covers FWS/CWS byte equality, Chinese and spaced paths, invalid SWF input, long paths (>260), de-duplication, automatic numbering, settings and project round-trips, and built-in kernel extraction with legacy-path deduplication — 11 checks in total.

End-to-end UI and conversion test (needs an interactive desktop; performs real conversions, switches language and captures screenshots):

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:exe ^
  /out:swf2exe_rebuild\bin\flow.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:swf2exe_rebuild\kernels\flash-32.0-sa.exe,kernels.flash-32.0-sa.exe ^
  /resource:swf2exe_rebuild\kernels\flash-11.4-sa.exe,kernels.flash-11.4-sa.exe ^
  swf2exe_rebuild\src\MainForm.cs swf2exe_rebuild\src\Theme.cs swf2exe_rebuild\src\Localization.cs swf2exe_rebuild\src\Ui\*.cs ^
  swf2exe_rebuild\src\Core\*.cs swf2exe_rebuild\src\Native\*.cs swf2exe_rebuild\tests\UiFlow.cs
swf2exe_rebuild\bin\flow.exe
```

## Command line

```
swf2exe_rebuild.exe                        open the graphical interface
swf2exe_rebuild.exe [options] <file or folder>...
  --out <dir>     output folder, defaults to <program folder>\Output
  --recursive     process folders recursively
  -h, --help      show help
```

The command line uses the built-in kernel selected in settings (32.0 by default). Conflicting output names are numbered automatically and existing files are never overwritten.

## Output format

The generated file is the player kernel EXE (from the built-in resource), followed by the raw SWF bytes and an 8-byte trailer:

```
[stub EXE][SWF bytes][uint32 0xFA123456][uint32 SWF length]
```

At startup the player reads the last 8 bytes, verifies the marker and plays the embedded SWF. The legacy tool used the same format; this project does not rewrite the SWF or patch the player, so output is byte-identical (the `FileEG.swf` build has SHA-256 `9460DDE3…BACCB00`).

The default is the built-in Flash Player 32.0; the built-in Flash Player 11.4 can be selected in the interface. The kernel determines which SWFs can play; ZWS (LZMA) files are packed as-is and need a kernel that supports them. 11.4 builds are about 8.9 MB and are the most compatible choice for old games and legacy AS3 content; 32.0 builds are about 15.5 MB and support newer AS3 APIs, video codecs and security fixes. Only these two kernels are offered; custom players are no longer accepted.

## Layout

```
swf2exe_rebuild\
  build.cmd, run-tests.cmd
  kernels\              Flash Player 11.4 and 32.0 standalone players (build inputs, embedded into the exe)
  scripts\pack.ps1      builds dist\swf2exe_rebuild-<version>-win64.zip
  src\Program.cs        entry point, command line, crash log
  src\MainForm.cs       main window and conversion flow
  src\Theme.cs          palette, DPI, fonts
  src\Localization.cs   three-language strings
  src\Ui\               custom buttons, selects, list, dialogs
  src\Core\             conversion, SWF validation, built-in kernel extraction, settings, projects, drop collection
  src\Native\           IFileOpenDialog and Win32 calls
  src\assets\           manifest and icon
  tests\                core tests and UI flow test
  docs\                 screenshots
```

## Release

```powershell
pwsh swf2exe_rebuild\scripts\pack.ps1
```

The script runs `build.cmd`, then stages `swf2exe_rebuild.exe`, the README files and `THIRD-PARTY.md`, and writes:

```
dist\swf2exe_rebuild-1.1.0-win64.zip
```

Unzip and run; no installer is needed. Kernels are embedded in the exe, so the release archive has no `kernels\` folder. The kernel cache lives in `%LOCALAPPDATA%\SwfToExe\kernels` and is re-extracted if missing or invalid. To update a kernel, replace the file in the source `kernels\` folder and rebuild.

## Version control

The repository contains all source, tests, docs and both player kernels (about 24 MB); `bin\` and `dist\` are ignored. Both kernels are embedded into the exe as build resources, so the release contains a single executable; `kernels\` files are renamed to `flash-11.4-sa.exe` and `flash-32.0-sa.exe` so their origin and version are obvious. Legacy settings paths `Lib\SA.exe` and `Lib\flashplayer_sa.exe` map to the built-in 11.4 and 32.0 kernels; external files are no longer read and duplicates no longer appear.

## Screenshots

![Light](docs/screenshot-light.png)

![Dark](docs/screenshot-dark.png)

Each file occupies three lines: name, source path and target path. The × at the end removes a single entry:

![List](docs/screenshot-list.png)

The About window (categories on the left, scrollable content on the right):

![About](docs/screenshot-about.png)

## Origin

- Original program: Trong SWF to EXE Converter (`sWf2eXe.exe`), credited to Trong® Corporation, website `wWw.Trong.Tk`.
- Copyright: © Trong® Corporation. All rights reserved.
- The rewrite reuses only the public output format and workflow and contains no code from the original program. Copyright in the original program remains with its author.
