using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Timbro.Core;

/// An .ico file: one PNG for each size.
public static partial class Ico
{
    public static readonly int[] Sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];

    public static byte[] Write(IReadOnlyList<(int Size, byte[] Png)> all)
    {
        var f = new MemoryStream(); using var w = new BinaryWriter(f);
        w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)all.Count); int at = 6 + 16 * all.Count;
        foreach (var (size, png) in all) { w.Write((byte)size); w.Write((byte)size); w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)32); w.Write(png.Length); w.Write(at); at += png.Length; } // 256 is written as 0
        foreach (var (_, png) in all) w.Write(png);
        return f.ToArray();
    }
    /// Only for the files that Write makes. Empty when it is something else.
    public static List<(int Size, byte[] Png)> Read(byte[] f)
    {
        var l = new List<(int, byte[])>(); if (f.Length < 6 || f[2] != 1) return l;
        int n = BinaryPrimitives.ReadUInt16LittleEndian(f.AsSpan(4)); if (f.Length < 6 + 16 * n) return l;
        for (int i = 0; i < n; i++)
        {
            var e = f.AsSpan(6 + 16 * i, 16); int length = BinaryPrimitives.ReadInt32LittleEndian(e[8..]), at = BinaryPrimitives.ReadInt32LittleEndian(e[12..]);
            if (length < 0 || at < 0 || (long)at + length > f.Length) return [];
            l.Add((e[0] == 0 ? 256 : e[0], f.AsSpan(at, length).ToArray()));
        }
        return l;
    }
    /// The name follows from what is in it. Windows remembers icons by the name of their file, so new colours need a new name.
    public static string Name(byte[] ico) => $"timbro-{Hash(ico)[..12]}.ico";
    public static bool Ours(string? file) => file != null && Pattern().IsMatch(file[(file.LastIndexOfAny(['\\', '/']) + 1)..]);
    [GeneratedRegex(@"^timbro-[0-9a-f]{12}\.ico$", RegexOptions.IgnoreCase)] private static partial Regex Pattern();
    public static string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
}
