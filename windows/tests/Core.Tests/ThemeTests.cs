using Timbro.Core;
using Xunit;

/// The expected colours were printed by the Mac app's own code.
public class ThemeTests
{
    static Palette Of(params (uint Rgb, double Weight)[] s) => Palette.Of("t", s.Select(x => new Swatch(Lab.Of(new(x.Rgb)), x.Weight)).ToList());
    static string Text(Scheme s) => string.Join(" ", new[] { s.Background, s.Surface, s.Border, s.Muted, s.Subtext, s.Text, s.Accent, s.OnAccent }.Concat(s.Ansi).Select(i => i.Hex));
    static readonly (uint, double)[] sample = [(0x1b2748, 0.7), (0xcaac7f, 0.3)];

    [Fact] public void TheSameThemesAsOnTheMac()
    {
        (string, (uint, double)[])[] all =
        [
            ("#131b2e #1f273b #394258 #778096 #afb7ca #e6ebf6 #caac7f #131b2e #394258 #da9c96 #91bb91 #c6aa77 #96aede #c79ec8 #71bdc1 #afb7ca #778096 #f5b5af #a9d5aa #e0c38f #afc7f9 #e1b7e3 #8bd7da #e6ebf6 #faf3ea #f1e8db #e0ceb4 #8c7e68 #5b5141 #262119 #7f6438 #faf3ea #262119 #8c5550 #4a724b #7b6230 #506591 #7c577e #237377 #5b5141 #8c7e68 #77413d #365d38 #674e1b #3d527c #674469 #005f63 #e0ceb4", sample),
            ("#1c1c1c #282828 #424242 #808080 #b7b7b7 #ebebeb #fe8c7b #1c1c1c #424242 #fc877a #6ec672 #d1a922 #7faefd #dc8ce0 #15c5cd #b7b7b7 #808080 #feb0a6 #87e08b #ecc246 #a9c9fd #f7a5fb #01e2eb #ebebeb #fef1ef #f7e5e2 #eac8c2 #957974 #614d4a #291f1d #ab4235 #fef1ef #291f1d #a93c34 #1c7a2a #7d630a #3063b8 #8e4393 #087479 #614d4a #957974 #922620 #036518 #665002 #1b4ea1 #782e7d #065e62 #eac8c2", [(0x808080, 0.9), (0xd96b5c, 0.1)]),
            ("#0c1d2e #18293b #324457 #708295 #aab9c9 #e3ecf6 #e49f72 #0c1d2e #324457 #dc9d85 #8dbc8e #cea672 #89b1e2 #c99ccb #69bec3 #aab9c9 #708295 #f7b69e #a6d6a6 #e8c08a #a2cbfd #e3b5e5 #83d8dd #e3ecf6 #fdf2ec #f5e6dd #e7cbb9 #927b6c #5f4f44 #28201b #96572a #fdf2ec #28201b #8e5540 #467348 #825e2a #436895 #7e5580 #107479 #5f4f44 #927b6c #79412d #335e35 #6e4b13 #30547f #69426c #005f63 #e7cbb9", [(0x24405c, 0.7), (0xd08c60, 0.3)]),
            ("#1c1c1c #282828 #424242 #808080 #b7b7b7 #ebebeb #bebebe #1c1c1c #424242 #d79d98 #93ba93 #bfad7b #94afdb #c59fc7 #77bcbf #b7b7b7 #808080 #f2b6b1 #acd4ac #d9c693 #adc9f6 #dfb8e1 #90d6d9 #ebebeb #f4f4f4 #e9e9e9 #d1d1d1 #808080 #525252 #222222 #555555 #f4f4f4 #222222 #8a5652 #4c714d #766434 #4e678e #7b587c #2b7276 #525252 #808080 #74433f #395d3a #625120 #3b5379 #664568 #105e62 #d1d1d1", []),
        ];
        foreach (var (want, s) in all) { var p = Of(s); Assert.Equal(want, Text(p.Dark) + " " + Text(p.Light)); }
        Assert.Equal(all[2].Item1, Text(Palette.Plain.Dark) + " " + Text(Palette.Plain.Light));
    }
    [Fact] public void TheSameSwatchesAsOnTheMac()
    {
        var pixels = Enumerable.Range(0, 900).Select(i => new Ink((uint)(i * 7919 % 256) << 16 | (uint)(i * 104729 % 200) << 8 | (uint)(i * 31 % 97))).ToList();
        Assert.Equal("#54a736:0.1733 #dd3d37:0.1356 #627536:0.1256 #9c3635:0.1133 #c6b436:0.1044 #ce8138:0.1033 #345030:0.0956 #5e243a:0.0822 #1e192f:0.0667", string.Join(" ", Extractor.Swatches(pixels).Select(s => FormattableString.Invariant($"{new Lch(s.Color.L, s.Color.Chroma, s.Color.Hue).Ink.Hex}:{s.Weight:F4}"))));
        Assert.Empty(Extractor.Swatches([])); Assert.Single(Extractor.Swatches(Enumerable.Repeat(new Ink(0x336699), 50).ToList()));
    }
    [Fact] public void TheSameFolderAsOnTheMac() { var (a, b, c, d) = Tint.Folder(Of(sample)); Assert.Equal("#947544 #d5b98f #b99967 #5a431e", $"{a.Hex} {b.Hex} {c.Hex} {d.Hex}"); }
    [Fact] public void ColoursInJson()
    {
        Assert.Equal(0x1b2748u, System.Text.Json.JsonSerializer.Deserialize<Ink>("\"#1b2748\"").Rgb); Assert.Equal("\"#00000f\"", System.Text.Json.JsonSerializer.Serialize(new Ink(15)));
        foreach (var bad in new[] { "\"1b2748\"", "\"#12\"", "\"#gggggg\"", "5", "null" }) Assert.Throws<System.Text.Json.JsonException>(() => System.Text.Json.JsonSerializer.Deserialize<Ink>(bad));
        Assert.Equal(21, new Ink(0).Contrast(new(0xffffff)), 2);
    }
    [Fact] public void TheFileOfTavolozza()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "palette.json")); var p = Palette.Parse(json)!;
        Assert.Equal("great-wave", p.Name); Assert.Equal("#caac7f", p.Dark.Accent.Hex); Assert.Equal("#e0ceb4", p.Light.Ansi[15].Hex);
        Assert.True(p.Same(Palette.Parse(json))); Assert.False(p.Same(Palette.Plain)); Assert.False(p.Same(null));
        foreach (var bad in new[] { "", "oops", "[]", "{}", "null", json[..200], json.Replace("\"version\" : 1", "\"version\" : 2"), json.Replace("#caac7f", "gold"), json.Replace("\"accent\"", "\"akzent\""), json.Replace("\"#344457\",", "") }) Assert.Null(Palette.Parse(bad));
    }
    [Fact] public void EveryThemeCanBeRead()
    {
        (uint, double)[][] all = [[], [(0, 1)], [(0xffffff, 1)], [(0x808080, 1)], [(0xffff00, 1)], [(0x0000ff, 1)], [(0x00ff00, 0.5), (0xff00ff, 0.5)], [(0xd96b5c, 0.5), (0xd9925c, 0.5)]];
        foreach (var p in all.Select(Of)) foreach (var s in new[] { p.Dark, p.Light })
        {
            Assert.True(s.Text.Contrast(s.Background) >= 7); Assert.True(s.Accent.Contrast(s.Background) >= 4.5);
            for (int k = 1; k < 7; k++) Assert.True(s.Ansi[k].Contrast(s.Background) >= 4.5);
        }
    }
    [Fact] public void AnAppKeepsItsShape()
    {
        var p = Of(sample); var r = Tint.Ramp(p); Assert.Equal(p.Dark.Background.Hex, r[0].Hex); Assert.Equal(p.Dark.Text.Hex, r[255].Hex);
        for (int i = 1; i < 256; i++) Assert.True(r[i].Luminance >= r[i - 1].Luminance - 0.002);
        byte[] b = [255, 255, 255, 255, 0, 0, 0, 128, 9, 9, 9, 0]; Tint.App(b, r);
        Assert.Equal<byte>([p.Dark.Text.B, p.Dark.Text.G, p.Dark.Text.R, 255, p.Dark.Background.B, p.Dark.Background.G, p.Dark.Background.R, 128, 9, 9, 9, 0], b);
    }
}
