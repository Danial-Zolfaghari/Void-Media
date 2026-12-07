# VOID Media

Local Windows x64 media player built with WPF and .NET 8.

## Run and build
Open `publish/VOID.Audio.exe` and keep its neighboring files. The default build includes the .NET runtime. LibVLC and its codecs are bundled; installing VLC separately is unnecessary.

Build: `dotnet build -c Release`
Publish: `dotnet publish -c Release --self-contained false -o publish`
Tests: `dotnet run --project Tests/Smoke.csproj -c Release`

## Navigation and playback
The left menu minimizes to a 76-pixel icon rail. Use the menu button to expand or minimize it. Downloaded, Formats and the duplicate sidebar playlist section have been removed. Playlist management stays in the Playlists page. Now Playing occupies the space previously used by Media Formats. Scrollbars are hidden while wheel/touchpad scrolling remains available.

Drag the dark title strip to move the window; double-click it to maximize/restore. F11, the fullscreen button or a video double-click opens video-only fullscreen without changing the main window. Escape restores the same decoder and paused/playback position. Video preserves its original aspect ratio.

- Left/Right: backward/forward exactly 5 seconds, clamped to the media boundaries.
- Up/Down: volume up/down exactly 5 percentage points, clamped to 0–100%.
- Space: play/pause.
- Text fields and open menus retain their editing/navigation keys.

All audio, video and fullscreen controls share the master volume. Changing files does not reset it. Volume percentages and seek timestamp previews appear on the sliders.

The bundled LibVLC engine supports common formats including MP3, WAV, FLAC, OGG, Opus, AAC, M4A, WMA, MP4, MKV, AVI, MOV, WebM, MPEG and transport streams. The importer recognizes 41 common extensions. A container extension does not guarantee that every codec, damaged file or protected stream can be played. Video frames are composited into WPF for reliable overlays and fullscreen; high-resolution video can use more CPU than a native GPU surface.

## Playlists and artwork
Create playlists with a name and description, add/import media, edit details, remove tracks and delete playlists without deleting source files. Visible up/down buttons reorder each row immediately and save the order. Boundary buttons are disabled. Shuffle and normal playback use the selected playlist.

Artwork comes from the file's embedded picture or an image with the same basename (`song.mp3` → `song.jpg` or `song.png`). Generic folder covers are never borrowed. Files without their own artwork get an individual identity graphic. Playlist thumbnails follow the first track in the saved order; individual track artwork remains independent.

## Library and settings
Music has Songs, Albums, Artists, Genres and Folders. Videos has category filters, sorting and grid/list views. Search uses the local collection. TagLibSharp reads available metadata. Unknown metadata is not fabricated.

Recommendations use local listening/viewing time, completions, skips, favorites and collection affinity. Queue and Lyrics are separate tabs; lyrics come from a same-name local `.lrc` or `.txt` file. Chapter cards initially provide evenly spaced navigation points; the plus button saves named chapter positions. Their illustrations are not extracted frames or detected scenes.

Settings supports startup view, expanded/icon navigation, minimized startup, remembering volume, decorative animation, local notifications and local recommendations. Apply saves the draft, Cancel discards it, and Reset prepares defaults. Backups contain library references and playlists, not copies of media. No online catalog, subscriptions, downloader or automatic updater is connected.

## Tests and dependencies
The isolated test suite uses `VOID_DATA_DIR` and generated media fixtures. It verifies actual decoded playback, volume persistence, seek bounds, key routing, portrait/landscape fullscreen, playlist order, per-file artwork, menu templates and page layouts. FLAC, OGG and MKV fixtures are produced with LibVLC from owned test signals.

Third-party notices and licenses are included. The cosmic banners in Assets were generated with image_gen; exact prompts accompany the delivery artifacts.

Latest UI corrections: media covers use Uniform sizing to display the complete image; minimized navigation centers each glyph; timeline clicks commit the clicked timestamp directly while thumb dragging remains available.


## Single-file Windows build
Run: dotnet publish VOID.Audio.csproj -p:PublishProfile=Portable -o portable
The portable build bundles .NET Desktop Runtime, LibVLC, artwork and licenses into one EXE. It extracts dependencies on first launch. The existing folder build remains available. Display mode choices are saved separately for Favorites, Recently Added, Watch Recently, Playlists and Videos. Playlist ordering is available in each media row's menu.


## Reference banner and playlist refresh
Music and Video now use the supplied reference compositions with separately rendered native text and working controls. Music includes artist navigation; video dots select the featured local video. The secondary music action saves a favorite using the existing local-library behavior.

Playlists use a compact cover sidebar and a portrait-cover detail card with Play, Shuffle, Edit and an actions menu. Real per-file artwork takes priority; playlists without artwork use the bundled space/city artwork. Metadata and counts continue to come from the local library. The layouts adapt to narrower windows.

Updated folder build: publish-updated/VOID.Audio.exe. The original publish folder is retained.
global.json permits newer installed SDKs while continuing to target .NET 8.

Reference artwork: Assets/music-reference.png, Assets/video-reference.png and Assets/playlist-space.png were reconstructed with image_gen from the supplied visual references.

## Publishing while an older build is running
The default build now produces exactly three entries in `publish`: `VOID.Audio.exe` (launcher), `App` (all application dependencies), and `Setup.exe` (standalone installer). Keep the launcher and App together for direct use, or distribute Setup.exe alone. Setup provides a destination chooser, a Start menu shortcut, an optional desktop shortcut, and an uninstaller inside App/Uninstall. Uninstall preserves Music/VOIDMedia. Quit the player from its tray menu before upgrading.

Run `powershell -ExecutionPolicy Bypass -File .\build.ps1`. On first use the script downloads the signed Inno Setup 7.1.0 compiler from the official release and prepares it in portable mode under `.tools/InnoSetup7`. See https://jrsoftware.org/isdl.php for compiler information and licensing. The small launcher uses Windows' built-in .NET Framework; the media app's .NET 8 runtime remains bundled. `-Portable` still produces the optional single EXE without an installer.

The installer uses a custom VOID night-sky and orbital theme, branded welcome and completion screens, short tailored instructions, clear location and desktop-shortcut steps, and a consistent progress footer. Its background art is generated by `Packaging/New-Artwork.ps1`; Inno Setup applies the themed artwork in `Packaging/Setup.iss`.

The Windows taskbar thumbnail includes native Previous, Play/Pause and Next buttons. They follow the existing queue and playback state, including changing the center control from Resume to Pause while playing. The buttons are created with the Windows ITaskbarList3 thumbnail-toolbar API; the tray's right-click menu remains available as before.

build.ps1 produces a self-contained Windows x64 folder by default, including .NET, VLC and artwork. Keep the complete folder together. This avoids extracting hundreds of native/runtime files on first launch. Use -Portable for the optional single-file build; that variant extracts its dependencies on first launch.
If publish is locked by a running program, the script delivers the new build into publish-ready-<build-id> and prints its exact path. It keeps the running version intact. When publish can be replaced, the old folder is retained as publish-backup-<build-id>. -Folder remains accepted for compatibility; the default now produces the fast-start folder build.

## Playback experience
Table rows use title artwork, artist, album, duration, a current-playing spectrum indicator, favorites and a media menu. Media, album, artist, folder and recommendation cards expose favorite state; collection hearts toggle the tracks in that collection together.

The duplicate video overlay buttons are removed. Playback settings, fullscreen and floating-player actions sit in the playback controls beside volume. Volume icons reflect mute and low/medium/high levels. Audio and video share embedded, fullscreen and resizable floating presentation modes; the original audible decoder and video surface remain in use across transitions. The floating window stays on top and remains independent when the main app is minimized.

The spectrum now comes from real signed 16-bit PCM decoded from the current file by a silent analysis decoder, with Hann-windowed FFT and logarithmic frequency bands. It follows playback position, pauses and volume. Silent media produces no artificial movement. Analysis requires an additional decoder while media is active.
Regression tests cover actual low/high-frequency tones, silence, mute icons, favorite persistence, and video/audio window transitions.


## Responsiveness and tray
The close button hides the window in the system tray. Right-click its icon for the custom Stop/Resume, Next music, Previous music and Quit menu; left-click restores the window. Stop pauses at the current position. Quit drains native cleanup asynchronously before terminating.

Native decoder operations are serialized off the UI thread. Thumbnail decoding runs on a separate STA dispatcher with a 480-pixel preview limit. Metadata loads in the background and is persisted. Hero art is decoded only when displayed and cached; large tables display 50 rows per page. Metadata and decoder work do not block the tray menu. Settings actions are inside the Settings hero banner.

Run `dotnet run --project Tests/Smoke.csproj` for functional and delayed-decoder responsiveness coverage. Setting `VOID_PROFILE=1` prints startup-stage timings for diagnosis.

Benchmark: `dotnet run --project Tests/Benchmark/Benchmark.csproj -c Release -- benchmark.json real` uses an isolated copy of the library (muted). Replace `real` with `1000` for generated WAV fixtures, or `quit` to measure the full tray Quit lifecycle. Original media and the original library store are not modified. Results distinguish UI command duration from decoder acknowledgement; the latter is polled at 20 ms. The first launch of a new build can vary with file-system and security scanning. `VOID_STARTUP_TRACE` may name a file for managed-startup, VLC, construction and first-render timings.
