using System.Text.Json;

namespace Timbro.Core;

/// The colours of one appearance. `Ansi` holds the sixteen terminal colours: eight normal, eight bright.
public sealed record Scheme
{
    public required Ink Background { get; init; }
    public required Ink Surface { get; init; }
    public required Ink Border { get; init; }
    public required Ink Muted { get; init; }
    public required Ink Subtext { get; init; }
    public required Ink Text { get; init; }
    public required Ink Accent { get; init; }
    public required Ink OnAccent { get; init; }
    public required Ink[] Ansi { get; init; }
}

/// What Tavolozza makes of a picture. The same code as there, and the same file: docs/palette-file.md in that repo.
public sealed record Palette
{
    public int Version { get; init; } = 1;
    public string Name { get; init; } = "";
    public required Scheme Dark { get; init; }
    public required Scheme Light { get; init; }

    /// Null for a missing, damaged or newer file.
    public static Palette? Parse(string json)
    {
        try { return JsonSerializer.Deserialize<Palette>(json, Store<AppState>.Json) is { Version: 1, Dark: { Ansi.Length: 16 }, Light: { Ansi.Length: 16 } } p ? p : null; }
        catch (JsonException) { return null; }
    }
    /// What the icons are made of. The same key, the same icons.
    [System.Text.Json.Serialization.JsonIgnore] public string Key => Dark.Accent.Hex + Dark.Background.Hex + Dark.Text.Hex;
    public bool Same(Palette? o) => o != null && Text == o.Text;
    string Text => JsonSerializer.Serialize(this, Store<AppState>.Json);

    public static Palette Of(string name, IReadOnlyList<Swatch> s) => new() { Name = name, Dark = Make(s, true), Light = Make(s, false) };
    /// For a wallpaper that can't be read.
    public static Palette Plain => Of("Timbro", [new(Lab.Of(new(0x24405c)), 0.7), new(Lab.Of(new(0xd08c60)), 0.3)]);

    /// Where the terminal colours sit on the wheel: red, green, yellow, blue, magenta, cyan.
    static readonly double[] hues = [25, 145, 90, 260, 325, 200];
    /// The way from one hue to another, from -180 to 180 degrees.
    static double Turn(double from, double to) { double d = (to - from) % 360; return d > 180 ? d - 360 : d < -180 ? d + 360 : d; }

    static Scheme Make(IReadOnlyList<Swatch> s, bool dark)
    {
        var coloured = s.Where(x => x.Color.Chroma > 0.035).ToList();
        // The ground takes the hue of the largest area on its own side of the light.
        var ground = s.Where(x => dark ? x.Color.L < 0.55 : x.Color.L > 0.6).Concat(s).Select(x => (Lab?)x.Color).FirstOrDefault() ?? new Lab(0.5, 0, 0);
        Lab? star = coloured.Count == 0 ? null : coloured.MaxBy(Score).Color;
        double h = ground.Chroma > 0.008 ? ground.Hue : star?.Hue ?? 260, tint = Math.Min(ground.Chroma, 0.04);
        Lch Grey(double l, double c) => new(l, tint * c, h);

        var background = Grey(dark ? 0.225 : 0.968, dark ? 1 : 0.35).Ink;
        var surface = Grey(dark ? 0.275 : 0.935, dark ? 1 : 0.5).Ink;
        var accent = (star is { } a ? new Lch(dark ? 0.76 : 0.52, Math.Min(0.16, Math.Max(0.07, a.Chroma)), a.Hue) : Grey(dark ? 0.8 : 0.45, 1)).Readable(background, 4.5);
        // Terminal colours lean towards the picture, but red has to stay red.
        double strength = coloured.Count == 0 ? 0.07 : Math.Min(0.145, Math.Max(0.075, coloured.Sum(x => x.Color.Chroma * x.Weight) / coloured.Sum(x => x.Weight) * 1.15));
        IEnumerable<Ink> Six(double lift) => hues.Select(b =>
        {
            double near = coloured.Select(x => Turn(b, x.Color.Hue)).Where(x => Math.Abs(x) < 40).OrderBy(Math.Abs).FirstOrDefault();
            return new Lch((dark ? 0.75 : 0.51) + lift, strength, b + Math.Clamp(near * 0.6, -16, 16)).Readable(background, 4.5);
        });
        Ink border = Grey(dark ? 0.38 : 0.86, 1).Ink, muted = Grey(0.6, 0.9).Readable(background, 3), subtext = Grey(dark ? 0.78 : 0.44, 0.7).Readable(background, 4.5), text = Grey(dark ? 0.94 : 0.25, 0.4).Readable(background, 7);
        // "Black" and "white" keep their meaning in both appearances.
        Ink[] ansi = dark ? [border, .. Six(0), subtext, muted, .. Six(0.08), text] : [text, .. Six(0), subtext, muted, .. Six(-0.07), border];
        return new() { Background = background, Surface = surface, Border = border, Muted = muted, Subtext = subtext, Text = text, Accent = accent, OnAccent = background.Contrast(accent) > text.Contrast(accent) ? background : text, Ansi = ansi };
    }
    /// Strong colours win, and a large area helps a little.
    static double Score(Swatch s) => s.Color.Chroma * Math.Pow(s.Weight, 0.3) * (s.Color.L is > 0.3 and < 0.9 ? 1 : 0.6);
}
