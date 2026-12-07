using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VoidAudio;

namespace VoidAudio.Services;

/// <summary>Native previous, play/pause, and next controls in the taskbar thumbnail.</summary>
internal sealed class TaskbarThumbnailToolbar : IDisposable
{
    private const int WmCommand = 0x0111;
    private const int ThbnClicked = 0x1800;
    private const uint ThbIcon = 0x2;
    private const uint ThbTooltip = 0x4;
    private const uint ThbFlags = 0x8;
    private const uint ThbEnabled = 0;
    private const uint ThbDisabled = 0x1;

    private readonly HwndSource source;
    private readonly ITaskbarList3 taskbar;
    private readonly Action<int> command;
    private readonly IntPtr[] icons = new IntPtr[3];
    private readonly ThumbButton[] buttons = new ThumbButton[3];
    private bool added;
    private bool disposed;

    public TaskbarThumbnailToolbar(Window window, Action<int> command)
    {
        this.command = command;
        source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)
            ?? throw new InvalidOperationException("The taskbar window is unavailable.");
        taskbar = (ITaskbarList3)new TaskbarList();
        try
        {
            Marshal.ThrowExceptionForHR(taskbar.HrInit());
            icons[0] = CreateIcon(0); // Previous
            icons[1] = CreateIcon(1); // Play; refreshed to Pause during playback
            icons[2] = CreateIcon(2); // Next
            buttons[0] = Button(1, "Previous", icons[0]);
            buttons[1] = Button(2, "Resume", icons[1]);
            buttons[2] = Button(3, "Next", icons[2]);
            source.AddHook(WindowMessage);
            Marshal.ThrowExceptionForHR(taskbar.ThumbBarAddButtons(source.Handle, (uint)buttons.Length, buttons));
            added = true;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Update(bool isPlaying, bool canPlay, bool canPrevious, bool canNext)
    {
        if (disposed || !added) return;
        var playIcon = CreateIcon(isPlaying ? 3 : 1); // Pause / Play
        if (icons[1] != IntPtr.Zero) DestroyIcon(icons[1]);
        icons[1] = playIcon;
        buttons[0] = Button(1, "Previous", icons[0], canPrevious ? ThbEnabled : ThbDisabled);
        buttons[1] = Button(2, isPlaying ? "Pause" : "Resume", icons[1], canPlay ? ThbEnabled : ThbDisabled);
        buttons[2] = Button(3, "Next", icons[2], canNext ? ThbEnabled : ThbDisabled);
        try { Marshal.ThrowExceptionForHR(taskbar.ThumbBarUpdateButtons(source.Handle, (uint)buttons.Length, buttons)); }
        catch (COMException ex) { System.Diagnostics.Trace.WriteLine("Taskbar controls update failed: " + ex.Message); }
    }

    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        int notification = unchecked((int)wParam);
        if (message == WmCommand && ((notification >> 16) & 0xFFFF) == ThbnClicked)
        {
            int id = notification & 0xFFFF;
            if (id is >= 1 and <= 3) { command(id); handled = true; }
        }
        return IntPtr.Zero;
    }

    private static ThumbButton Button(uint id, string tooltip, IntPtr icon, uint flags = ThbEnabled) => new()
    {
        Mask = ThbIcon | ThbTooltip | ThbFlags,
        Id = id,
        Flags = flags,
        Icon = icon,
        Tooltip = tooltip
    };

    // Draw bold, high-contrast media transport glyphs for the compact taskbar buttons.
    private static IntPtr CreateIcon(int kind)
    {
        const int size = 32;
        var primary = new SolidColorBrush(Color.FromRgb(244, 249, 252));
        primary.Freeze();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            // Windows renders these glyphs at about 16 px. Use filled geometry
            // and keep a clear gap between the transport bar and direction arrow.
            if (kind is 0 or 2)
            {
                var triangle = new StreamGeometry();
                using (var path = triangle.Open())
                {
                    if (kind == 0)
                    {
                        // Previous: left bar, then a clearly visible left-pointing triangle.
                        context.DrawRoundedRectangle(primary, null, new Rect(4, 8, 3.5, 16), 1, 1);
                        path.BeginFigure(new Point(26, 7), true, true);
                        path.LineTo(new Point(26, 25), true, false);
                        path.LineTo(new Point(10, 16), true, false);
                    }
                    else
                    {
                        // Next: right-pointing triangle, then a right bar.
                        path.BeginFigure(new Point(6, 7), true, true);
                        path.LineTo(new Point(6, 25), true, false);
                        path.LineTo(new Point(22, 16), true, false);
                    }
                }
                triangle.Freeze();
                context.DrawGeometry(primary, null, triangle);
                if (kind == 2)
                    context.DrawRoundedRectangle(primary, null, new Rect(24, 8, 3.5, 16), 1, 1);
            }
            else if (kind == 1)
            {
                var play = new StreamGeometry();
                using (var path = play.Open())
                {
                    path.BeginFigure(new Point(10, 6), true, true);
                    path.LineTo(new Point(26, 16), true, false);
                    path.LineTo(new Point(10, 26), true, false);
                }
                play.Freeze();
                context.DrawGeometry(primary, null, play);
            }
            else
            {
                context.DrawRoundedRectangle(primary, null, new Rect(8, 7, 5, 18), 1.2, 1.2);
                context.DrawRoundedRectangle(primary, null, new Rect(19, 7, 5, 18), 1.2, 1.2);
            }
        }
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[size * size * 4];
        bitmap.CopyPixels(pixels, size * 4, 0);
        var info = new BitmapInfo
        {
            Header = new BitmapInfoHeader
            {
                Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(), Width = size, Height = -size,
                Planes = 1, BitCount = 32, Compression = 0, SizeImage = (uint)pixels.Length
            }
        };
        IntPtr bits;
        IntPtr dc = GetDC(IntPtr.Zero);
        IntPtr color = CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
        ReleaseDC(IntPtr.Zero, dc);
        if (color == IntPtr.Zero || bits == IntPtr.Zero) throw new InvalidOperationException("Could not create taskbar control artwork.");
        Marshal.Copy(pixels, 0, bits, pixels.Length);
        IntPtr mask = CreateBitmap(size, size, 1, 1, IntPtr.Zero);
        var iconInfo = new IconInfo { IsIcon = true, Mask = mask, Color = color };
        try
        {
            var icon = CreateIconIndirect(ref iconInfo);
            return icon != IntPtr.Zero ? icon : throw new InvalidOperationException("Could not create a taskbar control icon.");
        }
        finally { DeleteObject(mask); DeleteObject(color); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (source != null) source.RemoveHook(WindowMessage);
        for (int i = 0; i < icons.Length; i++)
            if (icons[i] != IntPtr.Zero) { DestroyIcon(icons[i]); icons[i] = IntPtr.Zero; }
        if (Marshal.IsComObject(taskbar)) Marshal.FinalReleaseComObject(taskbar);
    }

    [StructLayout(LayoutKind.Sequential)] private struct BitmapInfoHeader
    {
        public uint Size; public int Width, Height; public ushort Planes, BitCount; public uint Compression, SizeImage;
        public int XPelsPerMeter, YPelsPerMeter; public uint ColorsUsed, ColorsImportant;
    }
    [StructLayout(LayoutKind.Sequential)] private struct BitmapInfo { public BitmapInfoHeader Header; public uint Color; }
    [StructLayout(LayoutKind.Sequential)] private struct IconInfo { [MarshalAs(UnmanagedType.Bool)] public bool IsIcon; public uint HotspotX, HotspotY; public IntPtr Mask, Color; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct ThumbButton
    {
        public uint Mask, Id, Bitmap; public IntPtr Icon; public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Tooltip;
    }

    [ComImport, Guid("56FDF344-FD6D-11d0-958A-006097C9A090"), ClassInterface(ClassInterfaceType.None)] private class TaskbarList { }
    [ComImport, Guid("EA1AFB91-9E28-4B86-90E9-9E9F8A5EEFAF"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList3
    {
        [PreserveSig] int HrInit(); [PreserveSig] int AddTab(IntPtr hwnd); [PreserveSig] int DeleteTab(IntPtr hwnd);
        [PreserveSig] int ActivateTab(IntPtr hwnd); [PreserveSig] int SetActiveAlt(IntPtr hwnd);
        [PreserveSig] int MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool fullscreen);
        [PreserveSig] int SetProgressValue(IntPtr hwnd, ulong completed, ulong total);
        [PreserveSig] int SetProgressState(IntPtr hwnd, uint state);
        [PreserveSig] int RegisterTab(IntPtr tab, IntPtr mdi); [PreserveSig] int UnregisterTab(IntPtr tab);
        [PreserveSig] int SetTabOrder(IntPtr tab, IntPtr insertBefore); [PreserveSig] int SetTabActive(IntPtr tab, IntPtr mdi, uint reserved);
        [PreserveSig] int ThumbBarAddButtons(IntPtr hwnd, uint count, [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] ThumbButton[] buttons);
        [PreserveSig] int ThumbBarUpdateButtons(IntPtr hwnd, uint count, [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] ThumbButton[] buttons);
        [PreserveSig] int ThumbBarSetImageList(IntPtr hwnd, IntPtr imageList);
        [PreserveSig] int SetOverlayIcon(IntPtr hwnd, IntPtr icon, [MarshalAs(UnmanagedType.LPWStr)] string description);
        [PreserveSig] int SetThumbnailTooltip(IntPtr hwnd, [MarshalAs(UnmanagedType.LPWStr)] string tooltip);
        [PreserveSig] int SetThumbnailClip(IntPtr hwnd, IntPtr rectangle);
    }

    [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateBitmap(int width, int height, uint planes, uint bitsPerPixel, IntPtr bits);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr CreateIconIndirect(ref IconInfo info);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
}
