namespace Timbro.Core;

/// The colours of the icons.
public static class Tint
{
    /// The tones of a folder: its back, the top and bottom of its front, and the symbol.
    public static (Ink Back, Ink Top, Ink Bottom, Ink Mark) Folder(Palette p)
    {
        var a = Lab.Of(p.Dark.Accent); double c = Math.Min(0.15, a.Chroma * 1.1);
        return (new Lch(0.58, c, a.Hue).Ink, new Lch(0.8, c * 0.85, a.Hue).Ink, new Lch(0.7, c, a.Hue).Ink, new Lch(0.4, c * 0.8, a.Hue).Ink);
    }
    /// What each brightness of an app's own icon becomes: shadows the background, lights the text.
    public static Ink[] Ramp(Palette p)
    {
        Lab dark = Lab.Of(p.Dark.Background), mid = Lab.Of(p.Dark.Accent), light = Lab.Of(p.Dark.Text);
        static Ink Between(Lab a, Lab b, double k) { var l = new Lab(a.L + (b.L - a.L) * k, a.A + (b.A - a.A) * k, a.B + (b.B - a.B) * k); return new Lch(l.L, l.Chroma, l.Hue).Ink; }
        return Enumerable.Range(0, 256).Select(v => v / 255.0).Select(x => x < 0.55 ? Between(dark, mid, x / 0.55) : Between(mid, light, (x - 0.55) / 0.45)).ToArray();
    }
    /// Pixels in the order blue, green, red, alpha, not multiplied by alpha.
    public static void App(byte[] bgra, Ink[] ramp)
    {
        for (int k = 0; k + 3 < bgra.Length; k += 4)
        {
            if (bgra[k + 3] == 0) continue;
            var i = ramp[Math.Min(255, (int)(0.299 * bgra[k + 2] + 0.587 * bgra[k + 1] + 0.114 * bgra[k]))]; bgra[k] = i.B; bgra[k + 1] = i.G; bgra[k + 2] = i.R;
        }
    }
}
