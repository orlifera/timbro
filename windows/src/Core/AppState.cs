using System.Text.Json.Serialization;

namespace Timbro.Core;

/// How a folder or shortcut was before the first stamp. Written down before anything is changed.
public sealed record Before
{
    /// The whole desktop.ini of a folder, or the whole .lnk file. Null: there was no desktop.ini.
    public byte[]? File { get; init; }
    public int FileAttributes { get; init; }
    public DateTime FileTime { get; init; }
    /// Whether the folder already had the read-only or system mark that makes Windows look into desktop.ini.
    public bool Marked { get; init; }
    /// The icon a shortcut had: a file, possibly none, and a number.
    public string Icon { get; init; } = "";
    public int IconIndex { get; init; }
    /// The file with the picture of a shortcut's own icon, in Timbro's data folder.
    public string? Picture { get; init; }
}

/// A folder or a shortcut that Timbro looks after.
public sealed record Item
{
    public string Path { get; init; } = "";
    /// The symbol on a folder. Null leaves it plain.
    public string? Symbol { get; init; }
    /// Whether it wears Timbro's icon now.
    public bool Stamped { get; init; }
    /// The colours of that icon.
    public string? Colours { get; init; }
    /// The name of that icon's file.
    public string? Icon { get; init; }
    /// The hash of the desktop.ini or .lnk that Timbro wrote. Null once somebody else has changed it too.
    public string? Written { get; init; }
    public Before? Before { get; init; }
    [JsonIgnore] public Item Bare => this with { Stamped = false, Colours = null, Icon = null, Written = null, Before = null };

    [JsonIgnore] public bool IsShortcut => Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase);
    [JsonIgnore] public string Name { get { var n = Path[(Path.TrimEnd('\\', '/').LastIndexOfAny(['\\', '/']) + 1)..].TrimEnd('\\', '/'); return IsShortcut ? n[..^4] : n; } }
    public bool At(string path) => Path.Equals(path, StringComparison.OrdinalIgnoreCase);
}

public sealed record AppState
{
    public List<Item> Items { get; init; } = [];
    /// Stamp again when the wallpaper or Tavolozza's palette changes.
    public bool KeepUp { get; init; }
    public AppState With(Item i) => this with { Items = Items.Select(o => o.At(i.Path) ? i : o).ToList() };
}

public static class Symbols
{
    public static readonly (string Id, string Label)[] All =
    [
        ("download", "Download"), ("document", "Document"), ("picture", "Picture"), ("film", "Film"), ("music", "Music"), ("code", "Code"),
        ("tools", "Tools"), ("brush", "Brush"), ("work", "Briefcase"), ("person", "Person"), ("home", "Home"), ("heart", "Heart"),
        ("star", "Star"), ("book", "Book"), ("school", "Graduation cap"), ("travel", "Airplane"), ("water", "Waves"), ("bolt", "Lightning"),
        ("camera", "Camera"), ("game", "Game controller"), ("cart", "Shopping cart"), ("box", "Box"), ("lock", "Lock"), ("leaf", "Leaf"),
    ];
    static readonly (string Part, string Id)[] familiar =
    [
        ("download", "download"), ("document", "document"), ("picture", "picture"), ("photo", "picture"), ("movie", "film"), ("video", "film"), ("music", "music"), ("desktop", "home"), ("code", "code"), ("dev", "code"), ("project", "tools"),
        ("design", "brush"), ("work", "work"), ("dive", "water"), ("travel", "travel"), ("game", "game"), ("book", "book"), ("personal", "person"),
    ];
    /// A fitting symbol for a folder with a familiar name.
    public static string? For(string name) => familiar.FirstOrDefault(f => name.Contains(f.Part, StringComparison.OrdinalIgnoreCase)).Id;
}
