namespace Timbro.Core;

/// Where Timbro keeps its hands off. Paths are Windows paths.
public sealed record Places
{
    public string Windows { get; init; } = @"C:\Windows";
    public string[] Programs { get; init; } = [@"C:\Program Files", @"C:\Program Files (x86)"];
    public string ProgramData { get; init; } = @"C:\ProgramData";
    /// The user's own folder, such as C:\Users\ada.
    public string Profile { get; init; } = "";
    public string Public { get; init; } = @"C:\Users\Public";

    static string Clean(string p)
    {
        p = p.Replace('/', '\\');
        if (p.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) p = @"\\" + p[8..]; else if (p.StartsWith(@"\\?\", StringComparison.Ordinal)) p = p[4..];
        return p.TrimEnd('\\');
    }
    static bool Is(string p, string place) => place != "" && p.Equals(Clean(place), StringComparison.OrdinalIgnoreCase);
    static bool In(string p, string place) => place != "" && (Is(p, place) || p.StartsWith(Clean(place) + "\\", StringComparison.OrdinalIgnoreCase));
    bool System(string p) => In(p, Windows) || Programs.Any(x => In(p, x));

    /// Why this can't be stamped, or null when it can.
    public string? Refusal(string path, string name)
    {
        var p = Clean(path);
        if (p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            if (In(p, ProgramData) || In(p, Public)) return $"{name} is a shortcut for everyone who uses this PC. Only an administrator can change it, so Timbro leaves it alone.";
            if (p.Contains(@"\User Pinned\", StringComparison.OrdinalIgnoreCase)) return $"{name} is pinned to the taskbar. Windows keeps its own icon there, so Timbro leaves it alone.";
            return System(p) ? Own(name) : null;
        }
        var parts = p.TrimStart('\\').Split('\\'); bool share = p.StartsWith(@"\\", StringComparison.Ordinal);
        if (parts.Length <= (share ? 2 : 1)) return $"{name} is a whole drive. Timbro only changes folders in it.";
        var top = parts[share ? 2 : 1];
        if (System(p) || In(p, ProgramData) || In(p, Profile + @"\AppData") || top.StartsWith('$') || top.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) || top.Equals("Recovery", StringComparison.OrdinalIgnoreCase)) return Own(name);
        if (Is(p, Profile) || Is(p, Public) || Is(p, Public + @"\Desktop") || (Profile != "" && Is(p, Profile[..Math.Max(0, Clean(Profile).LastIndexOf('\\'))]))) return Own(name);
        return null;
    }
    static string Own(string name) => $"{name} belongs to Windows or to a program, so Timbro leaves it alone.";
}
