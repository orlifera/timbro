namespace Timbro.Core;

/// Gives a folder an icon through its desktop.ini, and takes it off again. The icon's file is hidden inside the folder,
/// so it goes where the folder goes. The attributes come from outside, because only Windows has them all.
public sealed class FolderStamp(Func<string, FileAttributes> get, Action<string, FileAttributes> set)
{
    const FileAttributes Hidden = FileAttributes.Hidden | FileAttributes.System;
    const FileAttributes Marks = FileAttributes.ReadOnly | FileAttributes.System;
    static string Ini(string folder) => Path.Combine(folder, "desktop.ini");
    static byte[]? Read(string file)
    {
        if (!File.Exists(file)) return null;
        return new FileInfo(file).Length <= 1_000_000 ? File.ReadAllBytes(file) : throw new IOException("Its desktop.ini is not what Windows makes");
    }
    /// Whether the folder still has the icon that Timbro gave it.
    public static bool Wears(string folder) => Ico.Ours(DesktopIni.Icon(Read(Ini(folder))));

    /// How the folder is now. An icon that an earlier Timbro left, on this PC or another, doesn't count as its own.
    public Before Keep(string folder)
    {
        var file = Read(Ini(folder)); bool old = Ico.Ours(DesktopIni.Icon(file));
        if (old) file = DesktopIni.WithIconOf(file!, null);
        return new() { File = file, FileAttributes = file == null ? 0 : (int)get(Ini(folder)), FileTime = file == null ? default : File.GetLastWriteTimeUtc(Ini(folder)), Marks = old && file == null ? 0 : (int)(get(folder) & Marks) };
    }
    /// What the item will be after Put. Save it first: then a crash halfway can still be undone.
    public static (Item Item, byte[] Ini) Plan(Item i, byte[] ico)
    {
        var name = Ico.Name(ico); var now = Read(Ini(i.Path)); bool untouched = !i.Stamped || now == null || Ico.Hash(now) == i.Written;
        var ini = DesktopIni.With(untouched ? i.Before!.File : now, name);
        return (i with { Stamped = true, Icon = name, Written = untouched ? Ico.Hash(ini) : null }, ini);
    }
    public void Put(string folder, string icon, byte[] ico, byte[] ini)
    {
        var time = Directory.GetLastWriteTimeUtc(folder); var file = Path.Combine(folder, icon);
        Write(file, ico, Hidden); Write(Ini(folder), ini, Hidden);
        var a = get(folder); if ((a & Marks) == 0) set(folder, a | FileAttributes.ReadOnly);
        Clear(folder, icon); Directory.SetLastWriteTimeUtc(folder, time);
    }
    /// Brings back what Keep found, byte for byte. What somebody else has changed in desktop.ini since then stays.
    public void Undo(Item i)
    {
        string folder = i.Path, ini = Ini(folder); var b = i.Before ?? new(); var now = Read(ini); var time = Directory.GetLastWriteTimeUtc(folder);
        bool ours = true;
        if (now == null || Ico.Hash(now) == i.Written || (b.File != null && now.AsSpan().SequenceEqual(b.File))) Back(b.File);
        else if (Ico.Ours(DesktopIni.Icon(now)))
        {
            var rest = DesktopIni.WithIconOf(now, b.File); if (rest == null) Back(null); else { Write(ini, rest, Hidden); ours = b.Marks != 0; }
        }
        else ours = false; // somebody chose another icon
        // Windows may have put one mark in the place of the other.
        if (ours) { var a = get(folder); var back = a & ~Marks | (FileAttributes)b.Marks; if (back != a) set(folder, back); }
        Clear(folder, null); Directory.SetLastWriteTimeUtc(folder, time);

        void Back(byte[]? file)
        {
            if (file != null) { Write(ini, file, null); File.SetLastWriteTimeUtc(ini, b.FileTime); set(ini, (FileAttributes)b.FileAttributes); }
            else if (now != null) { set(ini, FileAttributes.Normal); File.Delete(ini); }
        }
    }
    void Write(string file, byte[] data, FileAttributes? a)
    {
        if (File.Exists(file)) set(file, FileAttributes.Normal); // Windows doesn't write over a hidden file
        // In place and never empty: Explorer may be reading, and it would remember a folder without an icon.
        using (var f = new FileStream(file, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read)) { f.Write(data); f.SetLength(data.Length); }
        if (a is { } v) set(file, v);
    }
    /// Removes the icons that Timbro made, except the one in use.
    void Clear(string folder, string? keep)
    {
        foreach (var f in Directory.GetFiles(folder, "timbro-*.ico")) if (Ico.Ours(f) && !Path.GetFileName(f).Equals(keep, StringComparison.OrdinalIgnoreCase)) { set(f, FileAttributes.Normal); File.Delete(f); }
    }
}
