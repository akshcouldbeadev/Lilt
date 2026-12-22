# Lilt

**Three lines. One song. Keep your place.**

Lilt floats synced lyrics above your Windows desktop. The line you’re singing stays bright in the middle, with the last line above and the next one waiting below. Keep your music in the browser and your lyrics where you can see them.

## Sing along in Hinglish

Prefer reading Hindi in Roman letters? Lilt turns **तुम ही हो** into **tum hi ho** on your device, keeping the original timing. Switch back to Devanagari in Settings. Spellings are approximate.

## Get started

1. Download **Lilt.exe** from this repository and open it on a modern 64-bit Windows 10 or 11 PC. The standalone build is unsigned. You can also build it from source below.
2. Start a song in your music app or browser. Try Apple Music on the web. Lilt follows the media session selected by Windows.
3. Choose **Enable auto lyrics**, search manually, or load a local LRC file in Settings.
4. Drag an edge to resize the window. Choose **Lyrics only** and move your pointer away to hide the controls.

## Make it yours

- **Find the right recording.** Choose a source in Settings or search for a different version by album and length.
- **Fix a timing mismatch.** Select Align and click the line as you hear it. Lilt remembers the correction for that song.
- **Match your desktop.** Adjust transparency and text size. Album art sets the background colors when available.
- **Follow the music.** Click a line to seek on supported players. Scroll to preview nearby lyrics.

## Compatibility and privacy

Lilt uses Windows media controls. Websites decide which track details, timing and playback controls they share. If playback time is unavailable, use the manual timer. Plain lyrics support scrolling only.

Automatic lookup sends the current title and artist to [LRCLIB](https://lrclib.net). Manual search sends your query. For local files, leave auto lookup off. Preferences and timing corrections stay in your Windows user profile.

## Build from source

Use Windows PowerShell on a 64-bit Windows PC with .NET Framework 4.8, WPF and Windows Runtime metadata. Run the following from the project folder.

```powershell
.\build.ps1
.\Lilt.exe test local | Out-String
.\Lilt.exe
```

The local checks cover lyric display, timestamps, recording selection, resizing and Hinglish. No API key is required.
