# Third-party components

VOID Media uses unmodified dynamically linked libraries:

- LibVLCSharp 3.10.1 — VideoLAN, LGPL 2.1 or later. Source: https://github.com/videolan/libvlcsharp/tree/3.10.1
- VideoLAN.LibVLC.Windows 3.0.24 — VideoLAN and contributors. LibVLC is LGPL 2.1 or later; bundled VLC modules and dependencies retain their own licenses. VLC source: https://download.videolan.org/pub/videolan/vlc/3.0.24/ and https://code.videolan.org/videolan/vlc/-/tree/3.0.24
- TagLibSharp 2.3.0 — TagLib# contributors, LGPL 2.1. Source: https://github.com/mono/taglib-sharp/tree/TaglibSharp-2.3.0.0

License texts are included in Licenses/. Native libraries are in libvlc/win-x64 and remain replaceable. These libraries are not affiliated with or endorsed by VOID Media. The source package contains the application and package references; NuGet restores the original dependencies.
