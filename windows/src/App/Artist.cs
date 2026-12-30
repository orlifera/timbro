using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Kit;
using Timbro.Core;

namespace Timbro;

/// Draws the icons, each size on its own.
static class Artist
{
    public static Color Color(this Ink i) => System.Windows.Media.Color.FromRgb(i.R, i.G, i.B);
    public static SolidColorBrush Brush(this Ink i, double opacity = 1) { var b = new SolidColorBrush(i.Color()) { Opacity = opacity }; b.Freeze(); return b; }

    static readonly Dictionary<string, string> glyphs = new()
    {
        ["download"] = "\uE896", ["document"] = "\uE8A5", ["picture"] = "\uE8B9", ["film"] = "\uE8B2", ["music"] = "\uE8D6", ["code"] = "\uE943",
        ["tools"] = "\uE90F", ["brush"] = "\uE771", ["work"] = "\uE821", ["person"] = "\uE77B", ["home"] = "\uE80F", ["heart"] = "\uEB51",
        ["star"] = "\uE734", ["book"] = "\uE82D", ["school"] = "\uE7BE", ["travel"] = "\uE709", ["bolt"] = "\uE945",
        ["camera"] = "\uE722", ["game"] = "\uE7FC", ["cart"] = "\uE7BF", ["box"] = "\uE7B8", ["lock"] = "\uE72E",
    };
    /// Not in the symbol font of Windows, so drawn here as lines.
    static readonly Dictionary<string, string> lines = new()
    {
        ["water"] = "M4,26 C14,12 24,12 34,26 S54,40 64,26 S84,12 96,26 M4,50 C14,36 24,36 34,50 S54,64 64,50 S84,36 96,50 M4,74 C14,60 24,60 34,74 S54,88 64,74 S84,60 96,74",
        ["water small"] = "M4,36 C18,14 32,14 50,34 S82,54 96,32 M4,74 C18,52 32,52 50,72 S82,92 96,70",
        ["leaf"] = "M8,12 C44,14 90,18 88,56 C86,88 46,88 26,68 C12,54 12,34 8,12 Z M36,40 C56,50 76,68 94,92",
        ["stamp"] = "M38,58 C44,46 42,40 38,32 C32,14 44,6 50,6 C56,6 68,14 62,32 C58,40 56,46 62,58 M22,58 H78 V74 H22 Z M16,92 H84",
    };
    static readonly Dictionary<string, Geometry> shapes = [];
    /// A symbol as a shape whose longer side is 100.
    public static Geometry Symbol(string id)
    {
        if (shapes.TryGetValue(id, out var done)) return done;
        var g = lines.TryGetValue(id, out var path) ? Geometry.Parse(path).GetWidenedPathGeometry(new Pen(Brushes.Black, 7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }).GetOutlinedPathGeometry()
            : new FormattedText(glyphs.GetValueOrDefault(id, "\uE8B7"), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ui.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 100, Brushes.Black, 1).BuildGeometry(default);
        var r = g.Bounds; double k = r.IsEmpty ? 1 : 100 / Math.Max(r.Width, r.Height);
        var all = Geometry.Combine(g, Geometry.Empty, GeometryCombineMode.Union, new MatrixTransform(k, 0, 0, k, -r.X * k, -r.Y * k)); all.Freeze(); return shapes[id] = all;
    }

    /// Windows' folder shape in the colours of the theme.
    public static RenderTargetBitmap Folder(Palette p, string? symbol, int px)
    {
        var tone = Tint.Folder(p); double k = px / 256.0; var v = new DrawingVisual();
        // Edges on whole pixels, or small icons get soft.
        double At(double x) => px <= 64 ? Math.Round(x * k, MidpointRounding.AwayFromZero) : x * k;
        double left = Math.Max(px < 32 ? 1 : 0, At(10)), right = px - left, top = At(38), shelf = Math.Max(At(62), top + 1), front = Math.Max(At(82), shelf + 1), bottom = At(218), round = Math.Max(1, 14 * k);
        using (var c = v.RenderOpen())
        {
            double tab = left + (right - left) * 0.40, slope = Math.Max(1, 26 * k);
            var back = new StreamGeometry();
            using (var g = back.Open())
            {
                var corner = new Size(round, round);
                g.BeginFigure(new(left, bottom - round), true, true); g.LineTo(new(left, top + round), true, false); g.ArcTo(new(left + round, top), corner, 0, false, SweepDirection.Clockwise, true, false);
                g.LineTo(new(tab - slope * 0.4, top), true, false); g.BezierTo(new(tab + slope * 0.2, top), new(tab + slope * 0.3, shelf), new(tab + slope, shelf), true, false);
                g.LineTo(new(right - round, shelf), true, false); g.ArcTo(new(right, shelf + round), corner, 0, false, SweepDirection.Clockwise, true, false); g.LineTo(new(right, bottom - round), true, false); g.LineTo(new(right - round, bottom - round), true, false); g.LineTo(new(left + round, bottom - round), true, false);
            }
            c.DrawGeometry(tone.Back.Brush(), null, back);
            var face = new Rect(left, front, right - left, bottom - front);
            c.DrawRoundedRectangle(new LinearGradientBrush(tone.Top.Color(), tone.Bottom.Color(), 90), null, face, round, round);
            if (px >= 48)
            {
                // A line of light on the front's upper edge.
                double thin = Math.Max(1, 2 * k); c.PushClip(new RectangleGeometry(face, round, round));
                c.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Colors.White) { Opacity = 0.35 }, thin), new Rect(face.X - thin, face.Y + thin / 2, face.Width + 2 * thin, face.Height + 20 * k), round, round); c.Pop();
            }
            if (symbol != null)
            {
                var shape = Symbol(px <= 24 && symbol == "water" ? "water small" : symbol); // three waves run together there
                var b = shape.Bounds; double share = px <= 24 ? 0.78 : px <= 64 ? 0.70 : 0.62, box = (bottom - front) * share, z = box / 100;
                double x = face.X + face.Width / 2 - b.Width * z / 2, y = face.Y + face.Height / 2 - b.Height * z / 2;
                if (px <= 64) { x = Math.Round(x); y = Math.Round(y); }
                c.PushTransform(new MatrixTransform(z, 0, 0, z, x, y));
                // The lines of the symbols are thin, about 6 of 100. Small ones get heavier.
                double extra = px > 64 ? 2.2 : Math.Max(0, (px <= 24 ? 1.2 : px <= 32 ? 1.4 : px <= 48 ? 1.7 : 2.1) / z - 6);
                c.DrawGeometry(tone.Mark.Brush(px <= 64 ? 1 : 0.9), extra > 0 ? new Pen(tone.Mark.Brush(px <= 64 ? 1 : 0.9), Math.Min(extra, 9)) { LineJoin = PenLineJoin.Round } : null, shape); c.Pop();
            }
        }
        var r = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
    public static BitmapSource App(Palette p, BitmapSource original)
    {
        var b = Pixels(original); Tint.App(b, Tint.Ramp(p)); var r = BitmapSource.Create(original.PixelWidth, original.PixelHeight, 96, 96, PixelFormats.Bgra32, null, b, original.PixelWidth * 4); r.Freeze(); return r;
    }

    public static byte[] FolderIco(Palette p, string? symbol) => Pack(Ico.Sizes.Select(s => (s, (BitmapSource)Folder(p, symbol, s))));
    public static byte[] Pack(IEnumerable<(int Size, BitmapSource Picture)> all) => Ico.Write(all.Select(x => (x.Size, Png(x.Picture))).ToList());
    public static List<(int Size, BitmapSource Picture)> Unpack(byte[] ico) => Ico.Read(ico).Select(x => (x.Size, Load(x.Png))).ToList();

    public static byte[] Pixels(BitmapSource s) { var b = s.Format == PixelFormats.Bgra32 ? s : new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0); var p = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(p, b.PixelWidth * 4, 0); return p; }
    public static byte[] Png(BitmapSource b) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b.Format == PixelFormats.Bgra32 ? b : new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0))); using var s = new MemoryStream(); e.Save(s); return s.ToArray(); }
    static BitmapSource Load(byte[] png) { using var s = new MemoryStream(png); var b = BitmapFrame.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); b.Freeze(); return b; }
    public static BitmapSource Scale(BitmapSource b, int px)
    {
        if (b.PixelWidth == px) return b;
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (var c = v.RenderOpen()) c.DrawImage(b, new Rect(0, 0, px, px));
        var r = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }

    /// For the tests: every symbol and every size, small ones also enlarged.
    public static void Sheet(Palette p, string file)
    {
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.NearestNeighbor);
        using (var c = v.RenderOpen())
        {
            c.DrawRectangle(Brushes.White, null, new Rect(0, 0, 1000, 500)); c.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(32, 32, 32)), null, new Rect(0, 500, 1000, 500)); double x = 10;
            for (int i = 0; i < Symbols.All.Length; i++) { var f = Folder(p, Symbols.All[i].Id, i < 12 ? 64 : 48); c.DrawImage(f, new Rect(10 + i % 12 * 80, 10 + i / 12 * 74, f.Width, f.Height)); c.DrawImage(Folder(p, Symbols.All[i].Id, 16), new Rect(10 + i % 12 * 80, 160 + i / 12 * 60, 48, 48)); c.DrawImage(Folder(p, Symbols.All[i].Id, 32), new Rect(10 + i % 12 * 80, 280 + i / 12 * 70, 64, 64)); }
            foreach (var s in Ico.Sizes) { c.DrawImage(Folder(p, "music", s), new Rect(x, 510, s, s)); x += s + 8; } x = 10;
            foreach (var s in new[] { 16, 20, 24, 32, 40, 48 }) { c.DrawImage(Folder(p, "document", s), new Rect(x, 780, s * 3, s * 3)); x += s * 3 + 10; }
        }
        var r = new RenderTargetBitmap(1000, 1000, 96, 96, PixelFormats.Pbgra32); r.Render(v); File.WriteAllBytes(file, Png(r));
    }
}
