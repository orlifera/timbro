using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Kit;
using Timbro.Core;

namespace Timbro;

/// The icon that a shortcut has by itself, in every size.
static class Originals
{
    public static List<(int Size, BitmapSource Picture)> Of(string shortcut)
    {
        using var s = new Shortcut(shortcut); var (file, index) = s.Icon;
        // An icon that an earlier Timbro left is not the shortcut's own.
        if (file != "" && !Ico.Ours(file) && FromFile(Environment.ExpandEnvironmentVariables(file), index) is { } a) return a;
        if (s.Target is { } t && FromFile(t, 0) is { } b) return b;
        return FromShell(s.Target is { } u && (System.IO.File.Exists(u) || System.IO.Directory.Exists(u)) ? u : shortcut);
    }
    /// Small sizes come from the drawings that the program has for them, not from a shrunk large one.
    public static List<(int Size, BitmapSource Picture)>? FromFile(string file, int index)
    {
        var l = new List<(int Size, BitmapSource Picture)>();
        foreach (var size in Ico.Sizes)
        {
            uint n = Native.PrivateExtractIcons(file, index, size, size, out var icon, out _, 1, 0);
            if (n is 0 or uint.MaxValue || icon == 0) return null;
            l.Add((size, Take(icon)));
        }
        return l;
    }
    static List<(int, BitmapSource)> FromShell(string path)
    {
        var info = new Native.SHFILEINFO(); Native.SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf<Native.SHFILEINFO>(), Native.SHGFI_SYSICONINDEX);
        var lists = new List<BitmapSource>(); var id = typeof(Native.IImageList).GUID;
        foreach (int which in new[] { 1, 0, 2, 4 }) // small, large, extra large, jumbo
            if (Native.SHGetImageList(which, ref id, out var list) == 0) { if (list.GetIcon(info.iIcon, 0, out var icon) == 0 && icon != 0) lists.Add(Take(icon)); Marshal.ReleaseComObject(list); }
        if (lists.Count == 0) throw new System.IO.IOException("Windows has no icon for it");
        // Windows puts a picture that is too small for the largest list in its corner.
        if (lists.Count > 1 && lists[^1].PixelWidth > 64 && Empty(lists[^1])) lists.RemoveAt(lists.Count - 1);
        return Ico.Sizes.Select(z => (z, Artist.Scale(lists.FirstOrDefault(p => p.PixelWidth >= z) ?? lists[^1], z))).ToList();
    }
    static bool Empty(BitmapSource b) { int w = b.PixelWidth, from = 64; var p = Artist.Pixels(new CroppedBitmap(b, new Int32Rect(from, from, w - from, b.PixelHeight - from))); for (int i = 3; i < p.Length; i += 4) if (p[i] != 0) return false; return true; }
    static BitmapSource Take(IntPtr icon) { try { var b = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; } finally { Native.DestroyIcon(icon); } }
}
