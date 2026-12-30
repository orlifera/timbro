using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Kit;
using Timbro.Core;
using Forms = System.Windows.Forms;

namespace Timbro;

static class Program
{
    static Engine engine = null!;
    static MainWindow window = null!;

    [STAThread]
    static int Main() => Host.Run("Timbro", Start, () => window.Show());

    static void Start()
    {
        engine = new();
        if (Host.Env("SNAPSHOT") is { } path) { Snapshot(path); return; }
        Application.Current.ThemeMode = Theme.Dark ? ThemeMode.Dark : ThemeMode.Light; window = new(engine); engine.Start();
        _ = new Tray("\uEB95", "Timbro", window.Show, Menu);
        // Somebody who opens Timbro wants to see it. When Windows opens it at sign-in, it stays quiet.
        Startup.Arguments = "--signin"; // then only the icon next to the clock
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--signin") < 0) window.Show();
    }
    static Forms.ContextMenuStrip Menu()
    {
        var m = new Forms.ContextMenuStrip();
        m.Items.Add("Open Timbro", null, (_, _) => window.Show()); m.Items.Add("Stamp everything again", null, (_, _) => engine.StampAll()); m.Items.Add(new Forms.ToolStripSeparator()); m.Items.Add("Quit Timbro", null, (_, _) => Host.Quit()); return m;
    }
    /// TIMBRO_SHOW=empty, problem, shortcut or sheet picks another screen.
    static void Snapshot(string path)
    {
        var show = Host.Env("SHOW"); engine.Sample(show == "empty", show == "problem"); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (show == "sheet") { Artist.Sheet(engine.Palette, path); Environment.Exit(0); }
        Application.Current.ThemeMode = Theme.Dark ? ThemeMode.Dark : ThemeMode.Light;
        var all = new MainWindow(engine, show switch { "problem" => @"C:\Users\Ada\Dive logs", "shortcut" => @"C:\Users\Ada\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Notepad.lnk", _ => null }).Build(); all.Width = 880; all.Height = 600;
        new Window { Content = all, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -32000, Top = -32000, SizeToContent = SizeToContent.WidthAndHeight }.Show();
        Host.Every(0.6, () => { File.WriteAllBytes(path, Artist.Png(Shot.Render(all))); Environment.Exit(0); });
    }
}
