using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Kit;

public static partial class Native
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct SHFILEINFO { public IntPtr hIcon; public int iIcon; public uint dwAttributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct SHFOLDERCUSTOMSETTINGS { public uint dwSize, dwMask; public IntPtr pvid, pszWebViewTemplate; public uint cchWebViewTemplate; public IntPtr pszWebViewTemplateVersion, pszInfoTip; public uint cchInfoTip; public IntPtr pclsid; public uint dwFlags; [MarshalAs(UnmanagedType.LPWStr)] public string? pszIconFile; public uint cchIconFile; public int iIconIndex; public IntPtr pszLogo; public uint cchLogo; }
    public const uint FCSM_ICONFILE = 0x10, FCS_FORCEWRITE = 2, SHGFI_ICONLOCATION = 0x1000, SHGFI_SYSICONINDEX = 0x4000;
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHGetSetFolderCustomSettings(ref SHFOLDERCUSTOMSETTINGS s, string folder, uint how);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern void SHUpdateImage(string file, int index, uint flags, int image);
    public const int SHCNE_UPDATEITEM = 0x2000;
    public const uint SHCNF_PATH = 5, SHCNF_FLUSHNOWAIT = 0x3000;
    public const int SPI_SETDESKWALLPAPER = 0x14, DWMWA_BORDER_COLOR = 34, DWMWA_CAPTION_COLOR = 35, DWMWA_TEXT_COLOR = 36;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SHGetFileInfo(string path, uint attributes, ref SHFILEINFO info, uint size, uint flags);
    [DllImport("shell32.dll")] public static extern int SHGetImageList(int size, ref Guid id, out IImageList list);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern void SHChangeNotify(int e, uint flags, string path, IntPtr nothing);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint PrivateExtractIcons(string file, int index, int width, int height, out IntPtr icon, out uint id, uint count, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string file, uint access, uint share, IntPtr security, uint how, uint flags, IntPtr template);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint GetFinalPathNameByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle file, StringBuilder path, uint size, uint flags);

    /// Where a path really leads, past links and short names. The path itself when Windows won't say.
    public static string RealPath(string path)
    {
        using var h = CreateFile(path, 0, 7 /* others may do anything */, IntPtr.Zero, 3 /* existing */, 0x02000000 /* folders too */, IntPtr.Zero); if (h.IsInvalid) return path;
        var b = new StringBuilder(32768); uint n = GetFinalPathNameByHandle(h, b, (uint)b.Capacity, 0); return n > 0 && n < b.Capacity ? b.ToString() : path;
    }

    [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IImageList { void Add(); void ReplaceIcon(); void SetOverlayImage(); void Replace(); void AddMasked(); void Draw(); void Remove(); [PreserveSig] int GetIcon(int i, int flags, out IntPtr icon); }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] public class ShellLink { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellLink
    {
        [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, IntPtr found, uint flags);
        void GetIDList(out IntPtr list); void SetIDList(IntPtr list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int size); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder folder, int size); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int size); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetHotkey(out short key); void SetHotkey(short key); void GetShowCmd(out int how); void SetShowCmd(int how);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, out int index); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int index);
    }

    [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")] public class DesktopWallpaper { }
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitor, [MarshalAs(UnmanagedType.LPWStr)] string file);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitor);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint index);
        uint GetMonitorDevicePathCount();
        RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor);
        void SetBackgroundColor(uint color);
        uint GetBackgroundColor();
    }
}
