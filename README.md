# VOID Media

<p align="center">
  <img src="Assets/void-icon.png" width="128" alt="VOID Media logo" />
</p>

<h3 align="center">Your media. Your universe. Your rules.</h3>

<p align="center">
  A native Windows music and video player built with .NET 8, WPF and LibVLC.<br/>
  A cinematic desktop experience for your personal media library, designed around local playback and independent control.
</p>

<p align="center">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" />
  <img alt="C Sharp" src="https://img.shields.io/badge/Language-C%23-68217A" />
  <img alt="Windows x64" src="https://img.shields.io/badge/Platform-Windows%20x64-0078D4?logo=windows11&logoColor=white" />
  <img alt="WPF" src="https://img.shields.io/badge/UI-WPF-2D7D9A" />
  <img alt="LibVLC" src="https://img.shields.io/badge/Engine-LibVLC-FF8800?logo=vlcmediaplayer&logoColor=white" />
</p>
<p align="center">
  <a href="https://github.com/Danial-Zolfaghari/Void-Media/releases"><img alt="Releases" src="https://img.shields.io/badge/Download-GitHub%20Releases-24292F?logo=github&logoColor=white" /></a>
  <img alt="Local first" src="https://img.shields.io/badge/Experience-Local%20First-2EA44F" />
  <img alt="Self contained" src="https://img.shields.io/badge/Distribution-Self--Contained-7856D8" />
</p>

<p align="center">
  <a href="#overview">Overview</a> ·
  <a href="#features">Features</a> ·
  <a href="#architecture">Architecture</a> ·
  <a href="#download-and-installation">Download</a> ·
  <a href="#build-from-source">Build</a> ·
  <a href="#testing-and-benchmarks">Testing</a>
</p>

<p align="center">
  <img src="Assets/hero-wide.png" width="100%" alt="VOID Media cosmic visual artwork" />
</p>

---

## Overview

**VOID Media** brings music, video, playlists, artwork, recommendations and playback controls together in a native Windows desktop workspace.

The application combines a cosmic visual identity with a LibVLC decoding engine, background metadata processing, real PCM-based audio visualization, and a consistent playback state across the main window, fullscreen and floating player.

It is designed for personal media collections rather than a streaming service: no online catalog, subscriptions, downloader or automatic updater is connected.

## Features

| Area | Capabilities |
|---|---|
| Music | Songs, albums, artists, genres, folders, favorites and listening history |
| Video | Category filters, sorting, grid/list views, fullscreen and floating playback |
| Library | Local search, metadata extraction, artwork, recently added media and local recommendations |
| Playlists | Create, edit, import, reorder, shuffle and remove tracks without deleting source files |
| Playback | Shared queue, persistent master volume, seek previews and keyboard shortcuts |
| Audio visualization | Real decoded PCM, Hann-windowed FFT and logarithmic frequency bands |
| Desktop integration | System tray, native taskbar media controls and resizable always-on-top player |
| Personalization | Startup view, navigation layout, volume memory, decorative animation and local notifications |
| Distribution | Self-contained Windows x64 folder, standalone installer and optional single EXE |

### Music & video

<table>
  <tr>
    <td width="50%"><img src="Assets/music-reference.png" alt="Music page artwork" width="100%" /></td>
    <td width="50%"><img src="Assets/video-reference.png" alt="Video page artwork" width="100%" /></td>
  </tr>
  <tr>
    <td><strong>Music</strong><br/>Browse artists, albums and tracks with independent media artwork and favorites.</td>
    <td><strong>Video</strong><br/>Explore your local collection and switch between embedded, fullscreen and floating playback.</td>
  </tr>
</table>

*The images above are bundled interface artwork, not application screenshots.*

### Playlists & artwork

- Create named playlists with descriptions; import and reorder tracks with persistent ordering.
- Play or shuffle the selected playlist. Removing tracks or playlists does not delete original files.
- Embedded pictures and same-basename images (for example, `song.mp3` and `song.jpg`) take priority.
- Files without their own artwork receive an individual identity graphic; generic folder covers are not borrowed.
- Playlist thumbnails reflect the first track in the saved order, with bundled fallback artwork where applicable.
- Media rows and collection cards expose favorite state; collection hearts toggle the corresponding tracks together.

### Playback experience

- Shared master volume across audio, video, fullscreen and floating controls; file changes do not reset it.
- Video retains its original aspect ratio. Fullscreen transitions preserve the playback position, pause state and active decoder.
- Resizable floating player stays on top and remains independent when the main window is minimized.
- Timeline clicks seek directly; dragging the thumb and timestamp previews are also supported.
- A collapsible navigation rail, grid/list preferences and hidden scrollbars keep the workspace compact while retaining wheel and touchpad scrolling.
- Queue and Lyrics are separate tabs; local lyrics are read from matching `.lrc` or `.txt` files.
- Chapter cards initially offer evenly spaced navigation points; custom named chapters can be saved. Chapter illustrations are not extracted scenes.

## Architecture

```mermaid
flowchart LR
    UI["Native WPF workspace"] --> LIB["Local library and playlists"]
    LIB --> META["TagLibSharp metadata"]
    LIB --> STORE["Local settings and library data"]
    LIB --> REC["Local recommendations"]
    UI --> CTRL["Shared playback state"]
    CTRL --> VLC["LibVLC decoding engine"]
    CTRL --> VIZ["Silent PCM analysis decoder"]
    VIZ --> FFT["Hann window / FFT"]
    FFT --> UI
    VLC --> AUDIO["Audio output"]
    VLC --> VIDEO["WPF video surface"]
    CTRL --> DESK["Tray and taskbar controls"]
    VIDEO --> MODES["Embedded / Fullscreen / Floating"]
```

### Engineering highlights

| Design | Implementation |
|---|---|
| Responsive playback | Native decoder operations are serialized off the UI thread |
| Background processing | Metadata loads asynchronously; thumbnail decoding uses a separate STA dispatcher |
| Efficient previews | Thumbnail preview limit of 480 pixels, on-demand cached hero art and 50-row table pages |
| Native desktop controls | Windows ITaskbarList3 thumbnail-toolbar integration and a custom tray menu |
| Audio spectrum | Signed 16-bit PCM from a separate silent decoder, analyzed using Hann-windowed FFT |
| Build resilience | Staged publishing, previous-build backups and fallback output when a running application locks the original folder |

The spectrum follows playback position, pause state and volume. Silent media does not generate synthetic activity. Analysis uses an additional decoder while media is active.

## Supported media formats

| Audio | Video |
|---|---|
| MP3, WAV, FLAC | MP4, MKV, AVI |
| OGG, Opus, AAC | MOV, WebM, MPEG |
| M4A, WMA | Transport streams |

The importer recognizes **41 common file extensions**. LibVLC and its codecs are bundled; installing VLC separately is unnecessary.

A recognized container extension does not guarantee playback of every codec, protected stream or damaged file. Video frames are composited into WPF to support overlays and fullscreen; high-resolution video may use more CPU than native GPU-surface playback.

## Keyboard shortcuts

| Key / action | Behavior |
|---|---|
| Space | Play / pause |
| Left / Right | Seek backward / forward by 5 seconds |
| Up / Down | Decrease / increase volume by 5 percentage points |
| F11 or video double-click | Open video-only fullscreen |
| Escape | Exit fullscreen |
| Title bar double-click | Maximize / restore main window |
| Close window | Hide to system tray |
| Tray icon left-click | Restore window |

Seek and volume operations are clamped to valid boundaries. Text fields and open menus retain their normal keyboard behavior.

The tray menu provides Stop/Resume, Next music, Previous music and Quit. Stop pauses at the current position; Quit waits for native cleanup before terminating. The Windows taskbar thumbnail provides Previous, Play/Pause and Next.

## Platform support

| Platform | Support | Notes |
|---|---|---|
| Windows x64 | ✅ Supported target | Native WPF application and Windows installer |
| Windows ARM64 / x86 | ❌ Not targeted | Current build targets x64 |
| Linux | ❌ Not supported | Windows-specific WPF and desktop integration |
| macOS | ❌ Not supported | Windows-specific WPF and desktop integration |

## Download and installation

Visit [GitHub Releases](https://github.com/Danial-Zolfaghari/Void-Media/releases) for published builds when available. If no release has been published, build the application from source using the instructions below.

| Build artifact | Usage |
|---|---|
| `Setup.exe` | Standalone Windows installer |
| `VOID.Audio.exe` + `App/` | Fast-start folder build; keep both together |
| `VOID.Audio.exe` (portable variant) | Single-file build; extracts bundled dependencies on first launch |

The default installer provides a destination chooser, Start menu shortcut, optional desktop shortcut and uninstaller. Uninstall preserves the current user's `Music/VOIDMedia` library data.

The distributed builds bundle the .NET Desktop Runtime, LibVLC, artwork and third-party notices. A separate .NET or VLC installation is not needed for those builds.

### Verify a downloaded file

```powershell
Get-FileHash .\Setup.exe -Algorithm SHA256
```

Compare the hash against an official checksum if one is published with the release.

## Build from source

### Requirements

- Windows x64
- .NET 8 SDK or a compatible newer SDK allowed by `global.json`
- Windows PowerShell or PowerShell 7
- Internet access for NuGet restore and initial installer compiler setup

### Clone

```powershell
git clone https://github.com/Danial-Zolfaghari/Void-Media.git
cd Void-Media
```

### Build application and installer (recommended)

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Expected output:

```text
publish/
├── VOID.Audio.exe
├── App/
└── Setup.exe
```

The script restores dependencies, publishes a self-contained Windows x64 application, builds the launcher and compiles the installer. On first use it obtains the signed Inno Setup compiler from the official release. See [Inno Setup](https://jrsoftware.org/isdl.php) for compiler information.

If a running application locks the old publish folder, the script writes the new build to `publish-ready-<build-id>` and prints the destination. If replacement is possible, the previous folder is retained as `publish-backup-<build-id>`. Quit through the tray before upgrading.

### Single-file portable build

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Portable
```

This produces a single `VOID.Audio.exe` in the publish directory (or the reported fallback directory). The portable variant extracts dependencies on first launch.

### Development build

```powershell
dotnet restore .\VOID.Audio.csproj
dotnet build .\VOID.Audio.csproj -c Release
dotnet run --project .\VOID.Audio.csproj -c Release
```

## Technology stack

| Component | Technology |
|---|---|
| Language / runtime | C# / .NET 8 |
| Desktop UI | Windows Presentation Foundation (WPF) |
| Media integration | LibVLCSharp 3.10.1 |
| Native playback engine | VideoLAN.LibVLC.Windows 3.0.24 |
| Media metadata | TagLibSharp 2.3.0 |
| Installer | Inno Setup |
| Build automation | PowerShell / .NET CLI |

## Project structure

```text
Void-Media/
├── Assets/                 # Visual identity and artwork
├── Models/                 # Application data models
├── Services/               # Application services
├── Native/                 # Native playback resources
├── Packaging/              # Launcher, installer and packaging
├── Properties/             # Project and publish configuration
├── Tests/                  # Smoke tests and benchmarks
├── Licenses/               # Third-party license texts
├── App.xaml
├── MainWindow.xaml
├── MainWindow.xaml.cs
├── LibraryExperience.cs
├── MediaPages.cs
├── PlayerPresentation.cs
├── PlayerWindows.cs
├── PerformanceExperience.cs
├── TrayExperience.cs
├── VlcSurface.cs
├── VOID.Audio.csproj
├── build.ps1
├── global.json
└── THIRD-PARTY-NOTICES.md
```

## Testing and benchmarks

Run the functional smoke suite:

```powershell
dotnet run --project Tests/Smoke.csproj -c Release
```

The isolated suite uses `VOID_DATA_DIR` and generated media fixtures. Coverage includes decoded playback, seek bounds, key routing, persistent volume and favorites, playlist ordering, per-file artwork, portrait/landscape fullscreen, real frequency analysis, silence, window transitions and delayed-decoder responsiveness.

Run the benchmark harness against an isolated copy of the local library (muted):

```powershell
dotnet run --project Tests/Benchmark/Benchmark.csproj -c Release -- benchmark.json real
```

Replace `real` with `1000` for generated WAV fixtures or `quit` for the full tray Quit lifecycle. The benchmark does not modify the original media or library store, and distinguishes UI command duration from decoder acknowledgement (polled at 20 ms).

Startup diagnostics:

```powershell
$env:VOID_PROFILE = "1"
$env:VOID_STARTUP_TRACE = "$PWD\startup-trace.txt"
dotnet run --project .\VOID.Audio.csproj -c Release
```

First-launch timings can vary due to filesystem and security scanning. No fixed benchmark figures are claimed here.

## Local data & privacy

Recommendations use local listening/viewing time, completions, skips, favorites and collection affinity. Available metadata is read from the media; unknown metadata is not fabricated.

Settings support Apply, Cancel and Reset workflows. Backups contain library references and playlists, not copies of media files. Keep the original media backed up separately. The application stores library data under the current user's `Music/VOIDMedia` folder.

## Third-party software & artwork

VOID Media uses LibVLCSharp, VideoLAN LibVLC and TagLibSharp. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) and [Licenses/](Licenses/) for component versions, source references and license texts. Native libraries remain replaceable. These components are not affiliated with or endorsed by VOID Media.

The bundled cosmic/reference artwork was generated or reconstructed with AI image generation; the installer applies its own VOID-themed artwork.

## Author

**Danial Zolfaghari** — [@Danial-Zolfaghari](https://github.com/Danial-Zolfaghari)  
Portfolio: [danial-zolfaghari.github.io](https://danial-zolfaghari.github.io/)

---

<p align="center">
  <strong>VOID Media</strong><br/>
  Built for your collection. Designed for your universe.
</p>
