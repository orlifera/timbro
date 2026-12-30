namespace Timbro.Core;

/// A colour of the picture and how much of the picture it covers, from 0 to 1.
public readonly record struct Swatch(Lab Color, double Weight);

public static class Extractor
{
    /// Groups the pixels into at most `count` colours, the largest first. No chance is involved: a picture always gives the same colours.
    public static List<Swatch> Swatches(IReadOnlyList<Ink> pixels, int count = 9)
    {
        var points = pixels.Select(Lab.Of).ToArray(); if (points.Length == 0) return [];
        double n = points.Length; var centres = new List<Lab> { new(points.Sum(p => p.L) / n, points.Sum(p => p.A) / n, points.Sum(p => p.B) / n) };
        // Start from colours that are far apart, so that a small bright spot gets a group too.
        var nearest = points.Select(p => p.Distance(centres[0])).ToArray();
        while (centres.Count < count)
        {
            int far = 0; for (int i = 1; i < nearest.Length; i++) if (nearest[i] > nearest[far]) far = i;
            if (nearest[far] <= 0.0009) break;
            centres.Add(points[far]); for (int i = 0; i < points.Length; i++) nearest[i] = Math.Min(nearest[i], points[i].Distance(points[far]));
        }
        var sizes = new int[centres.Count];
        for (int turn = 0; turn < 14; turn++)
        {
            var sum = new Lab[centres.Count]; Array.Clear(sizes);
            foreach (var p in points)
            {
                int best = 0; double d = double.PositiveInfinity;
                for (int i = 0; i < centres.Count; i++) { double x = p.Distance(centres[i]); if (x < d) { d = x; best = i; } }
                sum[best] = new(sum[best].L + p.L, sum[best].A + p.A, sum[best].B + p.B); sizes[best]++;
            }
            for (int i = 0; i < centres.Count; i++) if (sizes[i] > 0) centres[i] = new(sum[i].L / sizes[i], sum[i].A / sizes[i], sum[i].B / sizes[i]);
        }
        return Enumerable.Range(0, centres.Count).Where(i => sizes[i] > 0).Select(i => new Swatch(centres[i], sizes[i] / n)).OrderByDescending(s => s.Weight).ToList();
    }
}
