using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Kit;
using Timbro.Core;

namespace Timbro;

/// Knows the current theme and keeps the icons in step with it.
sealed class Engine
{
    public readonly Store<AppState> Store;
    public Palette Palette { get; private set; } = Palette.Plain;
    public bool FromTavolozza { get; private set; }
    public Dictionary<string, string> Problems { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// Something to tell, such as why a folder was not added.
    public string? Notice { get; private set; }
    public event Action? Changed;

    readonly Stamper stamper; readonly Dictionary<string, BitmapSource> previews = new(StringComparer.OrdinalIgnoreCase);
    readonly string file = Host.Env("TAVOLOZZA") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tavolozza", "palette.json");
    string? wallpaper; bool started, failed;

    public Engine()
    {
        Store = new(Host.DataFolder) { Problem = m => { failed = true; Host.Log("could not save: " + m); } };
        // TIMBRO_ONLY=folder;folder says where a copy with test settings may change icons. Otherwise only in its own data folder.
        later.Tick += (_, _) => { later.Stop(); foreach (var p in again) Stamper.Tell(p); again.Clear(); };
        stamper = new(Host.DataFolder, Host.CustomData == null ? null : (Host.Env("ONLY") ?? Host.DataFolder).Split(';'));
    }
    public void Start()
    {
        ReadTheme(); Host.Every(20, ReadTheme); Messages.On("app.tavolozza.palette", ReadTheme);
        Messages.Watch((IntPtr _, int m, IntPtr w, IntPtr _, ref bool _) => { if (m == Native.WM_SETTINGCHANGE && w == Native.SPI_SETDESKWALLPAPER) System.Windows.Application.Current.Dispatcher.BeginInvoke(ReadTheme); return 0; });
    }
    public void ReadTheme()
    {
        Palette? next = null;
        try { if (File.Exists(file)) next = Palette.Parse(File.ReadAllText(file)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        bool from = next != null, other = from != FromTavolozza || !started; FromTavolozza = from;
        if (from) wallpaper = null;
        else
        {
            if (Wallpaper() is not var (picture, plain)) { if (started) return; (picture, plain) = (null, new Ink(0x24405c)); } // Windows doesn't say: next time
            var stamp = picture == null ? $"plain {plain.Hex}" : $"{picture} {File.GetLastWriteTimeUtc(picture).Ticks}"; if (stamp == wallpaper) return;
            wallpaper = stamp; next = picture != null && Read(picture) is { } p ? Palette.Of(Path.GetFileNameWithoutExtension(picture), p) : Palette.Of(plain.Hex, [new(Lab.Of(plain), 1)]);
        }
        started = true;
        if (next!.Same(Palette)) { if (other) Changed?.Invoke(); return; }
        Palette = next; previews.Clear(); Host.Log($"colours of {next.Name}, accent {next.Dark.Accent.Hex}");
        // While Timbro was not running, the colours may have moved on: what is stamped catches up at the start too.
        if (Store.State.KeepUp) CatchUp();
        Changed?.Invoke();
    }
    /// The picture on the desktop of the main display, or the plain colour behind it.
    static (string? Picture, Ink Plain)? Wallpaper()
    {
        string? path = null; uint colour = 0;
        try
        {
            var d = (Native.IDesktopWallpaper)new Native.DesktopWallpaper();
            try
            {
                colour = d.GetBackgroundColor(); var main = Display.All().First(x => x.Primary).Bounds;
                for (uint i = 0, n = d.GetMonitorDevicePathCount(); i < n && string.IsNullOrEmpty(path); i++)
                {
                    var id = d.GetMonitorDevicePathAt(i);
                    try { var r = d.GetMonitorRECT(id); if (r.Left == main.Left && r.Top == main.Top) path = d.GetWallpaper(id); } catch (COMException) { } // a display that is off
                }
                if (string.IsNullOrEmpty(path)) path = d.GetWallpaper(null);
            }
            finally { Marshal.FinalReleaseComObject(d); }
        }
        catch (Exception e) when (e is COMException or InvalidOperationException) { Host.Log("no wallpaper: " + e.Message); return null; }
        return (File.Exists(path) ? path : null, new((colour & 255) << 16 | (colour & 0xff00) | colour >> 16 & 255));
    }
    static List<Swatch>? Read(string picture)
    {
        try
        {
            var b = new BitmapImage(); b.BeginInit(); b.UriSource = new Uri(picture); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.DecodePixelWidth = 112; b.EndInit();
            var p = Artist.Pixels(b); var ink = new List<Ink>(p.Length / 4); for (int i = 0; i < p.Length; i += 4) if (p[i + 3] >= 200) ink.Add(new((uint)(p[i + 2] << 16 | p[i + 1] << 8 | p[i])));
            return ink.Count > 0 ? Extractor.Swatches(ink) : null;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or UnauthorizedAccessException or COMException or FileFormatException or ArgumentException or OverflowException) { Host.Log($"could not read {picture}: {e.Message}"); return null; }
    }

    public BitmapSource? Preview(Item i)
    {
        if (previews.TryGetValue(i.Path, out var p)) return p;
        try { return previews[i.Path] = stamper.Preview(i, Palette, 256); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { return null; }
    }
    /// Paths of folders and shortcuts, as they are dropped or chosen.
    public string? Add(IEnumerable<string> paths)
    {
        var no = new List<string>(); string? last = null; Notice = null;
        foreach (var p in paths.Select(p => p.Length > 3 ? p.TrimEnd('\\') : p))
        {
            if (!Directory.Exists(p) && !File.Exists(p)) continue;
            if (Store.State.Items.FirstOrDefault(i => i.At(p)) is { } there) { last = there.Path; continue; }
            if (stamper.Refusal(p) is { } why) { no.Add(why); continue; }
            var item = new Item { Path = p }; if (!item.IsShortcut) item = item with { Symbol = Symbols.For(item.Name) };
            Store.Update(s => s with { Items = [.. s.Items, item] }); last = p;
        }
        if (no.Count > 0) Notice = no.Count == 1 ? no[0] : $"{no[0]} {(no.Count == 2 ? "One more was" : $"{no.Count - 1} more were")} left out.";
        Changed?.Invoke(); return last;
    }
    public void SetSymbol(Item i, string? symbol)
    {
        previews.Remove(i.Path); Save(i with { Symbol = symbol }); if (i.Stamped) Stamp(i with { Symbol = symbol }); else { Notice = null; Changed?.Invoke(); }
    }
    public void Stamp(Item i) => Change([i], x => stamper.Stamp(x, Palette, Save));
    public void StampAll() => Change(Store.State.Items, x => stamper.Stamp(x, Palette, Save));
    /// Only what wears other colours. What somebody has given another icon since stays alone.
    void CatchUp() => Change(Store.State.Items.Where(i => i.Stamped && i.Colours != Palette.Key && stamper.Wears(i)), x => stamper.Stamp(x, Palette, Save), quiet: true);
    public void Restore(Item i) => Change([i], stamper.Restore);
    public void RestoreAll() => Change(Store.State.Items, stamper.Restore);
    /// Takes an item off the list, with its old icon back on.
    public void Remove(Item i)
    {
        Change([i], stamper.Restore, quiet: true);
        if (!Problems.ContainsKey(i.Path) || !(File.Exists(i.Path) || Directory.Exists(i.Path))) { Problems.Remove(i.Path); previews.Remove(i.Path); Store.Update(s => s with { Items = s.Items.Where(o => !o.At(i.Path)).ToList() }); }
        Changed?.Invoke();
    }
    void Save(Item i) { failed = false; Store.Update(s => s.With(i)); if (failed) throw new IOException("the settings could not be saved"); } // without them there is no way back

    void Change(IEnumerable<Item> items, Func<Item, Item> work, bool quiet = false)
    {
        Notice = null; items = items.ToList();
        foreach (var i in items)
        {
            try { Save(work(i)); Problems.Remove(i.Path); }
            catch (Problem e) { Problems[i.Path] = e.Message; }
            catch (IOException e) { Problems[i.Path] = "Timbro could not save its list: " + e.Message; }
        }
        if (!quiet) Changed?.Invoke();
        // Explorer sees the files change and looks before the last one is written. Then it doesn't listen for a moment.
        again.UnionWith(items.Select(i => i.Path)); later.Stop(); later.Start();
    }
    readonly HashSet<string> again = new(StringComparer.OrdinalIgnoreCase); readonly System.Windows.Threading.DispatcherTimer later = new() { Interval = TimeSpan.FromSeconds(1.5) };
    /// Invented things, for the pictures.
    public void Sample(bool empty, bool problem)
    {
        ReadTheme(); if (empty) return;
        const string home = @"C:\Users\Ada\", start = home + @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs\";
        Item Folder(string n, bool on = false) => new() { Path = home + n, Symbol = Symbols.For(n), Stamped = on };
        Item[] all = [Folder("Downloads", true), Folder("Documents"), Folder("Dive logs"), Folder("Side projects", true), Folder("Recipes"), new() { Path = start + "Notepad.lnk", Stamped = true }, new() { Path = home + @"Desktop\Paint.lnk" }];
        Store.Update(s => s with { KeepUp = true, Items = [.. all] });
        foreach (var (n, exe) in new[] { ("Notepad", "notepad.exe"), ("Paint", "mspaint.exe") })
            if (Originals.FromFile(Path.Combine(Environment.SystemDirectory, exe), 0) is { } own) previews[all.First(i => i.Name == n).Path] = Artist.App(Palette, own[^1].Picture);
        if (problem) { Problems[all[2].Path] = "Dive logs is not there any more."; Notice = "Firefox is a shortcut for everyone who uses this PC. Only an administrator can change it, so Timbro leaves it alone."; }
    }
}
