using System.Text;

namespace Timbro.Core;

/// The file in which Windows keeps a folder's icon, among other things. Everything else in it stays as it is.
public static class DesktopIni
{
    const string Section = "[.ShellClassInfo]";
    static bool Wide(byte[] b) => b is [0xff, 0xfe, ..];
    // Files that aren't UTF-16 are in the code page of some PC. Latin-1 brings every byte back unchanged.
    static List<string> Lines(byte[] b) => (Wide(b) ? Encoding.Unicode.GetString(b, 2, b.Length - 2) : Encoding.Latin1.GetString(b)).Replace("\r\n", "\n").Split('\n').ToList();
    static byte[] Bytes(List<string> l, bool wide) { var s = string.Join("\r\n", l); return wide ? [0xff, 0xfe, .. Encoding.Unicode.GetBytes(s)] : Encoding.Latin1.GetBytes(s); }
    static string? Key(string line) => line.IndexOf('=') is > 0 and var k ? line[..k].Trim().ToLowerInvariant() : null;
    static bool Header(string line) => line.TrimStart().StartsWith('[');
    static bool Info(string line) => line.Trim().Equals(Section, StringComparison.OrdinalIgnoreCase);

    /// Takes the icon out of the lines and returns the lines that named it.
    static List<string> Take(List<string> l)
    {
        var icon = new List<string>(); bool inside = false;
        for (int i = 0; i < l.Count; i++)
        {
            if (Header(l[i])) { inside = Info(l[i]); continue; }
            if (inside && Key(l[i]) is ("iconresource" or "iconfile" or "iconindex")) { icon.Add(l[i]); l.RemoveAt(i--); }
        }
        return icon;
    }
    static byte[] Put(List<string> l, List<string> icon, bool wide)
    {
        int at = l.FindIndex(Info);
        if (at < 0) { while (l.Count > 0 && l[^1].Trim() == "") l.RemoveAt(l.Count - 1); at = l.Count; l.Add(Section); l.Add(""); }
        l.InsertRange(at + 1, icon); return Bytes(l, wide);
    }
    /// The file with this icon in it, such as "timbro-0123456789ab.ico".
    public static byte[] With(byte[]? file, string icon)
    {
        var l = file == null ? [] : Lines(file); Take(l); return Put(l, [$"IconResource={icon},0"], file != null && Wide(file));
    }
    /// The file with the icon that another one had. Null when nothing is left in it.
    public static byte[]? WithIconOf(byte[] file, byte[]? other)
    {
        var l = Lines(file); Take(l); var icon = other == null ? [] : Take(Lines(other));
        if (icon.Count > 0) return Put(l, icon, Wide(file));
        return l.All(x => x.Trim() == "" || Info(x)) ? null : Bytes(l, Wide(file));
    }
    /// The icon file it names, without the number after the comma.
    public static string? Icon(byte[]? file) => At(file).File;
    /// The icon file and the number of the icon in it.
    public static (string? File, int Index) At(byte[]? file)
    {
        if (file == null) return default;
        var icon = Take(Lines(file)); string? Value(string key) => icon.Where(x => Key(x) == key).Select(x => x[(x.IndexOf('=') + 1)..].Trim()).FirstOrDefault();
        if (Value("iconresource") is not { Length: > 0 } r) return (Value("iconfile"), int.TryParse(Value("iconindex"), out int n) ? n : 0);
        int k = r.LastIndexOf(','); return k > 0 ? (r[..k].Trim(), int.TryParse(r[(k + 1)..], out int m) ? m : 0) : (r, 0);
    }
}
