using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media.Imaging;
using Kit;
using Timbro.Core;

namespace Timbro;

/// Something that can be told to the person as it is.
sealed class Problem(string text) : Exception(text);

/// Puts icons on folders and shortcuts and takes them off again.
sealed class Stamper
{
    readonly FolderStamp folders = new(File.GetAttributes, File.SetAttributes);
    readonly Places places = new()
    {
        Windows = Folder(Environment.SpecialFolder.Windows), Programs = [Folder(Environment.SpecialFolder.ProgramFiles), Folder(Environment.SpecialFolder.ProgramFilesX86), Environment.GetEnvironmentVariable("ProgramW6432") ?? ""],
        ProgramData = Folder(Environment.SpecialFolder.CommonApplicationData), Profile = Folder(Environment.SpecialFolder.UserProfile), Public = Environment.GetEnvironmentVariable("PUBLIC") ?? @"C:\Users\Public",
    };
    static string Folder(Environment.SpecialFolder f) => Environment.GetFolderPath(f);
    /// The icons that shortcuts use, and their own pictures from before. Folders have theirs inside.
    readonly string icons, pictures;
    /// A copy that runs with test settings only touches what is in here.
    readonly string[]? only;

    public Stamper(string data, string[]? only) { icons = Path.Combine(data, "Icons"); pictures = Path.Combine(data, "Icons before Timbro"); this.only = only; }

    /// Why it can't be stamped, or null.
    public string? Refusal(string path)
    {
        var i = new Item { Path = path };
        if (!i.IsShortcut && File.Exists(path)) return Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase) ? $"{i.Name} is a program, and its file can't be changed. Add its shortcut from the desktop or the Start menu." : $"{i.Name} is not a folder or a shortcut.";
        var real = Native.RealPath(path);
        if (only != null && !only.Any(o => Inside(real, Native.RealPath(o)))) return $"{i.Name} is outside the test folder.";
        return places.Refusal(path, i.Name) ?? places.Refusal(real, i.Name);
    }
    static bool Inside(string p, string folder) => p.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    static bool There(Item i) => i.IsShortcut ? File.Exists(i.Path) : Directory.Exists(i.Path);

    void Check(Item i)
    {
        if (!There(i)) throw new Problem($"{i.Name} is not there any more.");
        if (Refusal(i.Path) is { } no) throw new Problem(no);
    }
    /// Whether it still has the icon that Timbro gave it. Yes when it can't be read now.
    public bool Wears(Item i)
    {
        try
        {
            if (!There(i)) return true;
            if (!i.IsShortcut) return FolderStamp.Wears(i.Path);
            using var s = new Shortcut(i.Path); return Mine(s.Icon.File);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { return true; }
    }
    bool Mine(string icon) => Ico.Ours(icon) && Inside(icon, icons);

    /// The own icon of a shortcut. After the first stamp it is the saved one.
    List<(int Size, BitmapSource Picture)> Original(Item i)
    {
        if (i.Before?.Picture is { } p && File.Exists(Path.Combine(pictures, p)) && Artist.Unpack(File.ReadAllBytes(Path.Combine(pictures, p))) is { Count: > 0 } l) return l;
        return Originals.Of(i.Path);
    }
    public BitmapSource Preview(Item i, Palette p, int px)
    {
        if (!i.IsShortcut) return Artist.Folder(p, i.Symbol, px);
        var all = Original(i); return Artist.App(p, all.FirstOrDefault(x => x.Size >= px).Picture ?? all[^1].Picture);
    }

    /// `save` gets the item before anything is changed, with all that is needed to undo it.
    public Item Stamp(Item item, Palette p, Action<Item> save) => Do(item, () =>
    {
        Check(item); var i = item;
        // Somebody chose another icon since: that one is the original now.
        if (i.Stamped && !Wears(i)) { Forget(i); i = i.Bare; }
        bool first = !i.Stamped; var worn = Worn(i.Path);
        try { return i.IsShortcut ? Link(i, p, save) : Dress(i, p, save); }
        catch when (first)
        {
            try { if (kept is { } k) Undo(k); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { Host.Log($"could not undo {i.Path}: {e.Message}"); }
            save(item.Bare); throw;
        }
        finally { kept = null; Tell(i.Path); Replace(worn); }
    });
    /// The item as it was saved last, for undoing a stamp that fails halfway.
    Item? kept;

    Item Dress(Item i, Palette p, Action<Item> save)
    {
        if (!i.Stamped) i = i with { Before = folders.Keep(i.Path) };
        var ico = Artist.FolderIco(p, i.Symbol); var (next, ini) = FolderStamp.Plan(i, ico); next = next with { Colours = p.Key }; save(kept = next); var time = Directory.GetLastWriteTimeUtc(i.Path); folders.Put(i.Path, next.Icon!, ico, ini);
        Flush(i.Path, next.Icon, 0);
        Directory.SetLastWriteTimeUtc(i.Path, time); return next.Written == null ? next : next with { Written = Ico.Hash(File.ReadAllBytes(Path.Combine(i.Path, "desktop.ini"))) };
    }
    Item Link(Item i, Palette p, Action<Item> save)
    {
        bool untouched = !i.Stamped || i.Written == Ico.Hash(File.ReadAllBytes(i.Path));
        if (!i.Stamped)
        {
            var own = Original(i); var name = Guid.NewGuid().ToString("N") + ".ico"; Directory.CreateDirectory(pictures); File.WriteAllBytes(Path.Combine(pictures, name), Artist.Pack(own));
            using var s = new Shortcut(i.Path); var (file, index) = s.Icon; bool old = Ico.Ours(file);
            i = i with { Before = new() { File = old ? null : File.ReadAllBytes(i.Path), FileTime = File.GetLastWriteTimeUtc(i.Path), Icon = old ? "" : file, IconIndex = old ? 0 : index, Picture = name } };
        }
        var ramp = Artist.Pack(Original(i).Select(x => (x.Size, Artist.App(p, x.Picture)))); var icon = Ico.Name([.. ramp, .. Encoding.UTF8.GetBytes(i.Path)]); var last = i.Icon;
        var next = i with { Stamped = true, Colours = p.Key, Icon = icon, Written = null }; save(kept = next);
        Directory.CreateDirectory(icons); var full = Path.Combine(icons, icon); File.WriteAllBytes(full, ramp);
        using (var s = new Shortcut(i.Path, change: true)) s.Icon = (full, 0);
        using (var s = new Shortcut(i.Path)) if (!s.Icon.File.Equals(full, StringComparison.OrdinalIgnoreCase)) throw new IOException("the shortcut kept its old icon");
        if (last != null && last != icon) File.Delete(Path.Combine(icons, last));
        return next with { Written = untouched ? Ico.Hash(File.ReadAllBytes(i.Path)) : null };
    }

    public Item Restore(Item item) => !item.Stamped ? item : Do(item, () =>
    {
        Check(item); var worn = Worn(item.Path); try { Undo(item); } finally { Tell(item.Path); Replace(worn); }
        return item.Bare;
    });
    void Undo(Item i)
    {
        if (!i.IsShortcut) { folders.Undo(i); Settle(i.Path); return; }
        if (i.Before is { } b)
        {
            var now = File.ReadAllBytes(i.Path);
            if (b.File != null && Ico.Hash(now) == i.Written) { File.WriteAllBytes(i.Path, b.File); File.SetLastWriteTimeUtc(i.Path, b.FileTime); }
            else { using var s = new Shortcut(i.Path, change: true); if (Mine(s.Icon.File)) s.Icon = (b.Icon, b.IconIndex); } // changed by its program meanwhile: only the icon goes back
        }
        Forget(i);
    }
    /// Explorer remembers the desktop.ini of a folder. Setting the icon that is in it once more through Windows makes it look again.
    static void Flush(string folder, string? icon, int index)
    {
        var s = new Native.SHFOLDERCUSTOMSETTINGS { dwSize = (uint)Marshal.SizeOf<Native.SHFOLDERCUSTOMSETTINGS>(), dwMask = Native.FCSM_ICONFILE, pszIconFile = icon, iIconIndex = index };
        if (Native.SHGetSetFolderCustomSettings(ref s, folder, Native.FCS_FORCEWRITE) is not 0 and var error) Host.Log($"{folder}: folder settings answered {error:x8}");
    }
    /// The same after an undo. Windows writes the file its own way, so the original goes back over it.
    static void Settle(string folder)
    {
        var ini = Path.Combine(folder, "desktop.ini"); if (!File.Exists(ini)) return;
        var data = File.ReadAllBytes(ini); FileAttributes a = File.GetAttributes(ini), b = File.GetAttributes(folder); DateTime t = File.GetLastWriteTimeUtc(ini), u = Directory.GetLastWriteTimeUtc(folder);
        try { var (icon, index) = DesktopIni.At(data); Flush(folder, icon, index); }
        finally
        {
            if (!File.Exists(ini) || !File.ReadAllBytes(ini).AsSpan().SequenceEqual(data))
            {
                // In place and never empty: Explorer may be reading, and it would remember a folder without an icon.
                if (File.Exists(ini)) File.SetAttributes(ini, FileAttributes.Normal);
                using var f = new FileStream(ini, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read); f.Write(data); f.SetLength(data.Length); Host.Log($"{folder}: desktop.ini put back over Windows' own");
            }
            File.SetLastWriteTimeUtc(ini, t); File.SetAttributes(ini, a); File.SetAttributes(folder, b); Directory.SetLastWriteTimeUtc(folder, u);
        }
    }
    /// Deletes what Timbro kept for a shortcut.
    void Forget(Item i)
    {
        if (!i.IsShortcut) return;
        if (i.Icon is { } n && Ico.Ours(n)) File.Delete(Path.Combine(icons, n));
        if (i.Before?.Picture is { } p && Path.GetFileName(p) == p) File.Delete(Path.Combine(pictures, p));
    }

    static Item Do(Item i, Func<Item> work)
    {
        try { return work(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException or ArgumentException or NotSupportedException)
        {
            Host.Log($"{i.Path}: {e}"); throw new Problem($"Windows did not allow a new icon for {i.Name}. It may be read-only, in use, or belong to somebody else.");
        }
    }
    /// The icon that Windows shows for it now: its file, its number in there, and its number in Windows' own list.
    static (string File, int Index, int Image) Worn(string path)
    {
        uint size = (uint)Marshal.SizeOf<Native.SHFILEINFO>(); Native.SHFILEINFO at = new(), list = new();
        Native.SHGetFileInfo(path, 0, ref at, size, Native.SHGFI_ICONLOCATION); Native.SHGetFileInfo(path, 0, ref list, size, Native.SHGFI_SYSICONINDEX); return (at.szDisplayName ?? "", at.iIcon, list.iIcon);
    }
    /// Whatever shows that icon looks again. Only for icons of one thing: the usual folder is on show in too many places.
    static void Replace((string File, int Index, int Image) worn) { if (worn.File != "" && !worn.File.EndsWith(@"\imageres.dll", StringComparison.OrdinalIgnoreCase)) Native.SHUpdateImage(worn.File, worn.Index, 0, worn.Image); }
    /// Explorer and the desktop show the change at once.
    public static void Tell(string path) => Native.SHChangeNotify(Native.SHCNE_UPDATEITEM, Native.SHCNF_PATH | Native.SHCNF_FLUSHNOWAIT, path, 0);
}
