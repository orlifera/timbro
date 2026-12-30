using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Timbro.Core;

/// One sRGB colour. In JSON it is a string such as "#1b2748".
[JsonConverter(typeof(InkText))]
public readonly record struct Ink(uint Rgb)
{
    public string Hex => $"#{Rgb:x6}";
    public byte R => (byte)(Rgb >> 16); public byte G => (byte)(Rgb >> 8); public byte B => (byte)Rgb;
    static double Linear(byte v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
    internal (double R, double G, double B) Lines => (Linear(R), Linear(G), Linear(B));
    public double Luminance { get { var (r, g, b) = Lines; return 0.2126 * r + 0.7152 * g + 0.0722 * b; } }
    /// The WCAG contrast ratio, from 1 to 21.
    public double Contrast(Ink o) => (Math.Max(Luminance, o.Luminance) + 0.05) / (Math.Min(Luminance, o.Luminance) + 0.05);
}
sealed class InkText : JsonConverter<Ink>
{
    public override Ink Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        var s = r.TokenType == JsonTokenType.String ? r.GetString()! : "";
        return s.Length == 7 && s[0] == '#' && uint.TryParse(s.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var v) ? new Ink(v) : throw new JsonException($"Not a colour: {s}");
    }
    public override void Write(Utf8JsonWriter w, Ink v, JsonSerializerOptions o) => w.WriteStringValue(v.Hex);
}

/// OKLab: equal distances look about equally different, which RGB and HSL do not give.
public readonly record struct Lab(double L, double A, double B)
{
    public double Chroma => Math.Sqrt(A * A + B * B);
    /// Degrees, 0 to 360.
    public double Hue { get { double d = Math.Atan2(B, A) * 180 / Math.PI; return d < 0 ? d + 360 : d; } }
    public double Distance(Lab o) { double x = L - o.L, y = A - o.A, z = B - o.B; return x * x + y * y + z * z; }
    public static Lab Of(Ink ink)
    {
        var (r, g, b) = ink.Lines;
        double x = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b), y = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b), z = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return new(0.2104542553 * x + 0.7936177850 * y - 0.0040720468 * z, 1.9779984951 * x - 2.4285922050 * y + 0.4505937099 * z, 0.0259040371 * x + 0.7827717662 * y - 0.8086757660 * z);
    }
}

/// Lightness, chroma and hue, the form in which the theme is designed.
public readonly record struct Lch(double L, double C, double H)
{
    /// The nearest colour a screen can show: the hue and lightness stay, the chroma gives way.
    public Ink Ink
    {
        get
        {
            double c = C; var v = Linear(c);
            while (c > 0 && !v.All(x => x > -0.0005 && x < 1.0005)) { c = Math.Max(0, c - 0.004); v = Linear(c); }
            uint Byte(double x) { x = Math.Clamp(x, 0, 1); return (uint)Math.Round((x <= 0.0031308 ? x * 12.92 : 1.055 * Math.Pow(x, 1 / 2.4) - 0.055) * 255, MidpointRounding.AwayFromZero); }
            return new(Byte(v[0]) << 16 | Byte(v[1]) << 8 | Byte(v[2]));
        }
    }
    double[] Linear(double c)
    {
        double a = c * Math.Cos(H * Math.PI / 180), b = c * Math.Sin(H * Math.PI / 180);
        double x = Math.Pow(L + 0.3963377774 * a + 0.2158037573 * b, 3), y = Math.Pow(L - 0.1055613458 * a - 0.0638541728 * b, 3), z = Math.Pow(L - 0.0894841775 * a - 1.2914855480 * b, 3);
        return [4.0767416621 * x - 3.3077115913 * y + 0.2309699292 * z, -1.2684380046 * x + 2.6097574011 * y - 0.3413193965 * z, -0.0041960863 * x - 0.7034186147 * y + 1.7076147010 * z];
    }
    /// Moves the lightness away from a background until the text on it can be read.
    public Ink Readable(Ink ground, double ratio)
    {
        var t = this; bool up = ground.Luminance < 0.18;
        while (t.Ink.Contrast(ground) < ratio && (up ? t.L < 1 : t.L > 0)) t = t with { L = Math.Clamp(t.L + (up ? 0.01 : -0.01), 0, 1) };
        return t.Ink;
    }
}
