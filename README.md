<h1 align="center">Lilt</h1>
<p align="center"><strong>Sing along without switching tabs.</strong><br>Three lines of synced lyrics that float above your desktop.</p>

<p align="center">
  <a href="https://github.com/akshcouldbeadev/Lilt/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/akshcouldbeadev/Lilt?style=flat-square&amp;color=984569"></a>
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-4769ac?style=flat-square">
  <img alt="Linux and macOS" src="https://img.shields.io/badge/Linux%20%7C%20macOS-Qt%206-684893?style=flat-square">
</p>

<p align="center"><a href="https://github.com/akshcouldbeadev/Lilt/releases/latest/download/Lilt.exe"><strong>Windows</strong></a> · <a href="https://github.com/akshcouldbeadev/Lilt/releases/latest/download/Lilt-Linux-x86_64.tar.gz"><strong>Linux</strong></a> · <a href="https://github.com/akshcouldbeadev/Lilt/releases/latest/download/Lilt-macOS-Universal.zip"><strong>Mac Apple silicon</strong></a> · <a href="https://github.com/akshcouldbeadev/Lilt/releases/latest/download/Lilt-macOS-x86_64.zip"><strong>Mac Intel</strong></a> · <a href="https://github.com/akshcouldbeadev/Lilt/releases">Release notes</a> · <a href="#build-from-source">Build from source</a></p>

<p align="center"><img src="docs/preview.png" width="480" alt="Lilt showing the current line in bright white between two softer lines, with a violet background and playback controls"></p>

*Windows preview shown above.* [All downloads and checksums](https://github.com/akshcouldbeadev/Lilt/releases/latest)

## Linux and macOS

| Platform | Getting started | Automatic playback |
| --- | --- | --- |
| Linux x86-64 | Install **playerctl** and Qt desktop prerequisites below. Extract the archive and run `./Lilt/Lilt`. | Music apps and browsers that share metadata via MPRIS |
| macOS Apple silicon or Intel | Extract the matching ZIP and open Lilt.app. The app is ad-hoc signed and not notarized. If macOS blocks it, use the source instructions below. | Music and Spotify via Apple Events, subject to your Automation permissions |

Start playback, then enable **Auto lyrics** or choose **Search**. In Settings, select a source or start a manual timer. For Mac browser playback, use Search and **Start at 0** at the beginning of a song. Drag the header to move the overlay and the lower-right corner to resize. Linux window managers may limit always-on-top behavior, particularly on Wayland.

On Ubuntu 22.04 or later, install the runtime dependencies with `sudo apt install playerctl libxcb-cursor0 libxkbcommon-x11-0 libegl1 libgl1`. A graphical desktop is required. The Linux and Mac builds use a violet gradient. Artwork colors and seeking via the progress bar are Windows features.

### Run from source on Linux or macOS

Use Python 3.12 in a virtual environment. The Linux media integration still needs playerctl.

```sh
cd linux-macos
python3.12 -m venv .venv
. .venv/bin/activate
python -m pip install -r requirements.txt
python lilt.py --test
python lilt.py
```

Qt for Python is dynamically bundled in the desktop archives. See [Qt licensing](https://doc.qt.io/qtforpython-6/licenses.html) and [Qt source archives](https://download.qt.io/archive/qt/).

## Start listening on Windows

1. Download **Lilt.exe** and open it on a 64-bit Windows 10 or 11 PC with .NET Framework 4.8. The portable executable is unsigned. No installer is required.
2. Play a song in a music app or browser that shares playback details with Windows. Try Apple Music on the web.
3. Select **Enable auto lyrics**, search for a recording, or open a local LRC file from Settings.

## Make the overlay yours

| To do this | Try this |
| --- | --- |
| Keep only the lyrics visible | Select **Lyrics only** and move the pointer away. Hover to bring the controls back. |
| Fit a corner of your screen | Drag the panel to move it or pull an edge to resize. Adjust the text size and transparency in Settings. |
| Sing in Hinglish | Switch between **तुम ही हो** and **tum hi ho** in Settings. Lilt converts Hindi locally and keeps the timing. Spelling is approximate. |
| Correct the timing | Select **Align**, then click the line as you hear it. Lilt saves the adjustment for that song. |
| Find a different recording | Search by title and artist, then check the album and duration. Choose a synced result for automatic scrolling. |

## Playback and privacy

On Windows, Lilt follows Windows media controls. If the wrong app is active, choose a source in Settings. Some websites omit playback time or disable seeking. Use the manual timer when timing is missing. Plain lyrics support manual scrolling.

Auto lyrics sends the current title and artist to [LRCLIB](https://lrclib.net). Manual searches send your query. Leave automatic lookup off to use local files only. Window preferences and timing corrections stay in your local user profile.

## Build from source

For Windows, from the `windows` folder, run these commands in 64-bit Windows PowerShell with .NET Framework 4.8, WPF and Windows Runtime metadata installed.

```powershell
.\build.ps1
.\Lilt.exe test local | Out-String
.\Lilt.exe
```

The offline checks cover timestamps, recording selection, alignment, resizing, Hinglish and the three-line layout.

## Project folders

- [Windows](windows) contains the C# app, build script, executable and NuGet project.
- [Linux and macOS](linux-macos) share one Python app and dependency list.
- [Documentation](docs) contains the release notes and preview image.

## Distribution

[Releases](https://github.com/akshcouldbeadev/Lilt/releases) include the standalone EXE, a portable ZIP and SHA-256 checksums. The **Lilt.Windows** NuGet tools package contains the same program under `tools/Lilt.exe`. It is intended for distributing the desktop app.

[Report an issue](https://github.com/akshcouldbeadev/Lilt/issues/new) with your Windows version, playback app and steps to reproduce the problem. Please leave out private listening history.
