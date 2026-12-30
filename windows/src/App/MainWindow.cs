using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Kit;
using Timbro.Core;
using Path = System.Windows.Shapes.Path;

namespace Timbro;

/// The one window: the things to stamp at the left, the chosen one and the colours at the right.
sealed class MainWindow
{
    readonly Engine engine; Window? window; ScrollViewer? shelf; string? chosen;
    public MainWindow(Engine engine, string? chosen = null) { this.engine = engine; this.chosen = chosen; engine.Changed += Refresh; }
    /// Windows' own setting decides between the light and the dark half of the theme.
    Scheme S => Theme.Dark ? engine.Palette.Dark : engine.Palette.Light;
    Item? Chosen => engine.Store.State.Items.FirstOrDefault(i => i.Path == chosen) ?? engine.Store.State.Items.FirstOrDefault();

    public void Show()
    {
        if (window == null)
        {
            window = new Window { Title = "Timbro", Width = 896, Height = 640, MinWidth = 640, MinHeight = 560, WindowStartupLocation = WindowStartupLocation.CenterScreen, AllowDrop = true, UseLayoutRounding = true };
            using (var s = typeof(MainWindow).Assembly.GetManifestResourceStream("app.ico")!) window.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            window.SourceInitialized += (_, _) => Dress();
            window.Closing += (_, e) => { if (Application.Current.Dispatcher.HasShutdownStarted) return; e.Cancel = true; window.Hide(); }; // Timbro stays next to the clock
            window.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link & e.AllowedEffects : DragDropEffects.None; if (e.Effects == DragDropEffects.None && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effects = DragDropEffects.Copy & e.AllowedEffects; e.Handled = true; };
            window.Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] p) window.Dispatcher.BeginInvoke(() => Add(p)); }; // the other program waits until this returns
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += (_, _) => window.Dispatcher.BeginInvoke(() => { Dress(); Refresh(); });
        }
        window.Content = Build(); window.Show(); if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate(); Native.SetForegroundWindow(new WindowInteropHelper(window).Handle);
    }
    /// The title bar in the colour of the window.
    void Dress()
    {
        var h = new WindowInteropHelper(window!).Handle; if (h == 0) return;
        static int Ref(Ink i) => i.R | i.G << 8 | i.B << 16;
        Application.Current.ThemeMode = Theme.Dark ? ThemeMode.Dark : ThemeMode.Light;
        int dark = Theme.Dark ? 1 : 0, back = Ref(S.Background), text = Ref(S.Text), edge = Ref(S.Border);
        Native.DwmSetWindowAttribute(h, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, 4); Native.DwmSetWindowAttribute(h, Native.DWMWA_CAPTION_COLOR, ref back, 4);
        Native.DwmSetWindowAttribute(h, Native.DWMWA_TEXT_COLOR, ref text, 4); Native.DwmSetWindowAttribute(h, Native.DWMWA_BORDER_COLOR, ref edge, 4);
    }
    void Refresh()
    {
        if (window == null || !window.IsVisible) return;
        // Everything is built anew. The place in the list and the keyboard's stay.
        double at = shelf?.VerticalOffset ?? 0; var key = (Keyboard.FocusedElement as FrameworkElement)?.Uid;
        Dress(); window.Content = Build(); shelf?.ScrollToVerticalOffset(at);
        if (!string.IsNullOrEmpty(key)) window.Dispatcher.BeginInvoke(() => Find(window, key)?.Focus(), System.Windows.Threading.DispatcherPriority.Loaded);
    }
    static UIElement? Find(DependencyObject o, string uid)
    {
        if (o is Control { Focusable: true } e && e.Uid == uid) return e;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) if (Find(VisualTreeHelper.GetChild(o, i), uid) is { } f) return f;
        return null;
    }
    void Add(string[] paths) { if (engine.Add(paths) is { } p) { chosen = p; Refresh(); } }

    public FrameworkElement Build()
    {
        var s = S; var all = new Grid { Background = s.Background.Brush() };
        all.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); all.ColumnDefinitions.Add(new() { Width = new(300) });
        // Windows' own controls take their colours from here.
        void Tone(Ink i, params string[] names) { foreach (var n in names) all.Resources[n] = i.Brush(); }
        void Veil(Ink i, double a, params string[] names) { foreach (var n in names) all.Resources[n] = i.Brush(a); }
        Tone(s.Text, "TextFillColorPrimaryBrush", "ButtonForeground", "ButtonForegroundPointerOver", "ButtonForegroundPressed", "CheckBoxForeground", "CheckBoxForegroundUnchecked", "CheckBoxForegroundChecked"); Tone(s.Subtext, "TextFillColorSecondaryBrush", "ControlStrongStrokeColorDefaultBrush");
        Tone(s.Accent, "AccentFillColorDefaultBrush", "AccentButtonBackground", "CheckBoxCheckBackgroundFillChecked", "CheckBoxCheckBackgroundStrokeChecked"); Veil(s.Accent, 0.9, "AccentFillColorSecondaryBrush", "AccentButtonBackgroundPointerOver", "CheckBoxCheckBackgroundFillCheckedPointerOver", "CheckBoxCheckBackgroundStrokeCheckedPointerOver"); Veil(s.Accent, 0.8, "AccentFillColorTertiaryBrush", "AccentButtonBackgroundPressed", "CheckBoxCheckBackgroundFillCheckedPressed", "CheckBoxCheckBackgroundStrokeCheckedPressed");
        Tone(s.OnAccent, "TextOnAccentFillColorPrimaryBrush", "TextOnAccentFillColorSecondaryBrush", "AccentButtonForeground", "AccentButtonForegroundPointerOver", "AccentButtonForegroundPressed", "CheckBoxCheckGlyphForeground", "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver", "CheckBoxCheckGlyphForegroundCheckedPressed");
        Veil(s.Text, 0.10, "ControlFillColorDefaultBrush"); Veil(s.Text, 0.16, "ControlFillColorSecondaryBrush"); Veil(s.Text, 0.06, "ControlFillColorTertiaryBrush", "ControlAltFillColorSecondaryBrush");
        TextElement(all, s);
        var left = new DockPanel();
        if (engine.Notice is { } n)
        {
            var close = Ui.IconButton("\uE711", "Hide this message", () => engine.Add([])); close.Uid = "notice"; ((TextBlock)close.Content).Foreground = s.Text.Brush(); var t = Text(n, 13, s.Text); t.Margin = new(0, 0, 10, 0);
            var note = new Border { Background = s.Surface.Brush(), BorderBrush = s.Border.Brush(), BorderThickness = new(1), CornerRadius = new(8), Padding = new(14, 8, 8, 8), Margin = new(20, 0, 20, 16), Child = Ui.Between(t, close) }; AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Polite);
            DockPanel.SetDock(note, Dock.Bottom); left.Children.Add(note);
        }
        left.Children.Add(engine.Store.State.Items.Count == 0 ? Empty(s) : Shelf(s)); all.Children.Add(left);
        var side = new Border { Background = s.Surface.Brush(), Padding = new(22, 20, 22, 22), Child = Side(s, Chosen) }; Grid.SetColumn(side, 1); all.Children.Add(side); return all;
    }
    static void TextElement(Grid g, Scheme s) { System.Windows.Documents.TextElement.SetForeground(g, s.Text.Brush()); System.Windows.Documents.TextElement.SetFontFamily(g, Ui.Font); }
    static TextBlock Text(string t, double size, Ink colour, bool bold = false) { var b = Ui.Text(t, size, bold); b.Foreground = colour.Brush(); return b; }

    UIElement Shelf(Scheme s)
    {
        var p = new WrapPanel { Margin = new(16, 14, 8, 16) };
        foreach (var i in engine.Store.State.Items)
        {
            bool problem = engine.Problems.ContainsKey(i.Path); var status = problem ? "Problem" : i.Stamped ? "Stamped" : "Preview";
            var picture = new Image { Source = engine.Preview(i), Width = 88, Height = 88, Margin = new(0, 0, 0, 4) }; RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            var name = Text(i.Name, 13, s.Text); name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis; name.TextAlignment = TextAlignment.Center;
            var under = Text(status, 12, problem ? s.Ansi[1] : i.Stamped ? s.Accent : s.Subtext); under.TextAlignment = TextAlignment.Center;
            var b = Flat(Ui.Column(2, picture, name, under), i.Path == Chosen?.Path ? s.Surface : null, s, 10, () => { chosen = i.Path; Refresh(); });
            b.Width = 128; b.Padding = new(8, 10, 8, 12); b.Margin = new(0, 0, 6, 8); b.Uid = i.Path; b.ToolTip = i.Path; AutomationProperties.SetName(b, $"{i.Name}, {status}"); p.Children.Add(b);
        }
        return shelf = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = p };
    }
    UIElement Empty(Scheme s)
    {
        var picture = new Image { Source = Artist.Folder(engine.Palette, "stamp", 256), Width = 170, Height = 170 }; RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
        var title = Text("Drop folders and shortcuts here", 24, s.Text, bold: true); title.TextAlignment = TextAlignment.Center; var sub = Text("You see the new icon first. Nothing changes until you stamp it.", 14, s.Subtext); sub.TextAlignment = TextAlignment.Center;
        var buttons = Ui.Line(8, Named(Ui.Button("Choose folders…", ChooseFolders), "folders"), Named(Ui.Button("Choose shortcuts…", () => ChooseShortcuts(Environment.SpecialFolder.DesktopDirectory)), "shortcuts")); buttons.HorizontalAlignment = HorizontalAlignment.Center;
        var c = Ui.Column(14, picture, title, sub, buttons); c.VerticalAlignment = VerticalAlignment.Center; c.Margin = new(24); return c;
    }
    UIElement Side(Scheme s, Item? item)
    {
        var bottom = Ui.Column(8, Text(engine.FromTavolozza ? "Colours from Tavolozza" : "Colours from your wallpaper", 13, s.Subtext), Strip(s),
            Named(Ui.Check("Keep up with the colours", engine.Store.State.KeepUp, v => engine.Store.Update(x => x with { KeepUp = v })), "keep", "Stamps again when the wallpaper or Tavolozza’s theme changes"),
            Named(Ui.Check("Open when I sign in", Startup.On, v => Startup.On = v), "startup"));
        if (engine.Store.State.Items.Count > 0)
        {
            var add = Named(Ui.Button("Add…", () => { }), "add"); add.Click += (_, _) => Menu(add);
            var row = Ui.Between(Ui.Line(8, Named(Ui.Button("Stamp all", () => engine.StampAll()), "stamp all"), Named(Ui.Button("Restore all", engine.RestoreAll), "restore all")), add); row.Margin = new(0, 8, 0, 0); foreach (var b in row.Children.OfType<StackPanel>().SelectMany(p => p.Children.OfType<Button>())) b.Padding = new(10, 5, 10, 6); bottom.Children.Add(row);
        }
        bottom.Margin = new(0, 16, 0, 0); DockPanel.SetDock(bottom, Dock.Bottom); var d = new DockPanel(); d.Children.Add(bottom); if (item == null) { d.LastChildFill = false; return d; }

        var name = Text(item.Name, 22, s.Text, bold: true); name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis; name.ToolTip = item.Name;
        var path = Text(item.IsShortcut && item.Path.Contains(@"\Start Menu\", StringComparison.OrdinalIgnoreCase) ? "In the Start menu" : System.IO.Path.GetDirectoryName(item.Path) ?? "", 12, s.Subtext); path.TextWrapping = TextWrapping.NoWrap; path.TextTrimming = TextTrimming.CharacterEllipsis; path.ToolTip = item.Path;
        var top = Ui.Column(16, Ui.Column(2, name, path), item.IsShortcut ? Text("The program’s own icon in the colours of the theme. If it is pinned to the taskbar, the old icon may stay there.", 13, s.Subtext) : Picker(s, item));
        void Then(FrameworkElement e, double gap) { e.Margin = new(0, gap, 0, 0); top.Children.Add(e); }
        if (engine.Problems.TryGetValue(item.Path, out var p)) Then(Text(p, 13, s.Ansi[1]), 14);
        Then(Ui.Line(8, item.Stamped ? Named(Ui.Button("Restore", () => engine.Restore(item)), "stamp") : Named(Ui.Button("Stamp", () => engine.Stamp(item), main: true), "stamp"), Named(Ui.Button("Remove", () => engine.Remove(item)), "remove", "Takes it off the list, with its old icon back on")), 16);
        d.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = top }); return d;
    }
    static T Named<T>(T e, string uid, string? tip = null) where T : FrameworkElement { e.Uid = uid; e.ToolTip = tip; return e; }

    UIElement Picker(Scheme s, Item item)
    {
        var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 6, Margin = new(-2, 0, -2, 0) };
        foreach (var (id, label) in Symbols.All)
        {
            bool on = item.Symbol == id; var shape = new Path { Data = Artist.Symbol(id), Fill = (on ? s.OnAccent : s.Text).Brush(), Stretch = Stretch.Uniform, Width = 17, Height = 17 };
            var b = Flat(shape, on ? s.Accent : s.Background, s, 6, () => engine.SetSymbol(item, on ? null : id)); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Height = 36; b.Margin = new(2); b.Uid = "symbol " + id; b.ToolTip = label; AutomationProperties.SetName(b, on ? label + ", chosen" : label); g.Children.Add(b);
        }
        return g;
    }
    static Border Strip(Scheme s)
    {
        var g = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 }; Ink[] all = [s.Accent, .. s.Ansi[1..7]];
        for (int i = 0; i < all.Length; i++) g.Children.Add(new Border { Background = all[i].Brush(), CornerRadius = new(i == 0 ? 7 : 0, i == 6 ? 7 : 0, i == 6 ? 7 : 0, i == 0 ? 7 : 0), Margin = new(0, 0, i == 6 ? 0 : -0.5, 0) });
        return new Border { Height = 14, Child = g, Margin = new(0, 0, 0, 2) };
    }
    /// A button that is only a rounded patch of colour, a little stronger under the pointer.
    static Button Flat(UIElement content, Ink? back, Scheme s, double round, Action click)
    {
        var border = new FrameworkElementFactory(typeof(Border), "patch"); border.SetValue(Border.CornerRadiusProperty, new CornerRadius(round)); border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1)); border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        var inside = new FrameworkElementFactory(typeof(ContentPresenter)); inside.SetBinding(FrameworkElement.MarginProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent }); inside.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch); inside.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); border.AppendChild(inside);
        var t = new ControlTemplate(typeof(Button)) { VisualTree = border }; var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true }; over.Setters.Add(new Setter(Border.BorderBrushProperty, s.Muted.Brush(), "patch")); t.Triggers.Add(over);
        var b = new Button { Template = t, Content = content, Background = back?.Brush() ?? Brushes.Transparent, Padding = new(0), Foreground = s.Text.Brush() }; if (content is Path p) p.HorizontalAlignment = HorizontalAlignment.Center; b.Click += (_, _) => click(); return b;
    }

    void Menu(Button at)
    {
        var m = new ContextMenu { PlacementTarget = at, Placement = System.Windows.Controls.Primitives.PlacementMode.Top };
        void Row(string text, Action a) { var i = new MenuItem { Header = text }; i.Click += (_, _) => a(); m.Items.Add(i); }
        Row("Folders…", ChooseFolders); Row("Shortcuts on the desktop…", () => ChooseShortcuts(Environment.SpecialFolder.DesktopDirectory)); Row("Shortcuts in the Start menu…", () => ChooseShortcuts(Environment.SpecialFolder.Programs)); m.IsOpen = true;
    }
    void ChooseFolders() { var d = new Microsoft.Win32.OpenFolderDialog { Multiselect = true, Title = "Choose folders" }; if (d.ShowDialog(window) == true) Add(d.FolderNames); }
    void ChooseShortcuts(Environment.SpecialFolder from)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, DereferenceLinks = false, Filter = "Shortcuts|*.lnk", InitialDirectory = Environment.GetFolderPath(from), Title = "Choose shortcuts" }; if (d.ShowDialog(window) == true) Add(d.FileNames);
    }
}
