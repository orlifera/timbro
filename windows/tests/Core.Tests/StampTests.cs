using System.Text;
using Timbro.Core;
using Xunit;

public class StampTests
{
    readonly string folder = Directory.CreateTempSubdirectory().FullName;
    readonly Dictionary<string, FileAttributes> marks = []; // the Mac has no hidden or system files
    FileAttributes Get(string p) => marks.GetValueOrDefault(p, Directory.Exists(p) ? FileAttributes.Directory : FileAttributes.Archive);
    FolderStamp Stamp => new(Get, (p, a) => { Assert.True(File.Exists(p) || Directory.Exists(p), p); marks[p] = a; });
    string Ini => Path.Combine(folder, "desktop.ini");
    static byte[] B(string s) => Encoding.Latin1.GetBytes(s);
    static readonly byte[] one = Ico.Write([(16, [1, 2, 3])]), two = Ico.Write([(16, [4, 5])]);
    const FileAttributes Hidden = FileAttributes.Hidden | FileAttributes.System;

    Item Put(Item i, byte[] ico)
    {
        if (!i.Stamped) i = i with { Before = Stamp.Keep(i.Path) };
        var (next, ini) = FolderStamp.Plan(i, ico); Stamp.Put(i.Path, next.Icon!, ico, ini); return next;
    }
    Item Fresh => new() { Path = folder };
    string[] Files => Directory.GetFiles(folder).Select(f => Path.GetFileName(f)!).Order().ToArray();

    [Fact] public void APlainFolder()
    {
        var time = new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Utc); Directory.SetLastWriteTimeUtc(folder, time);
        var i = Put(Fresh, one); Assert.True(FolderStamp.Wears(folder)); Assert.Null(i.Before!.File);
        Assert.Equal($"[.ShellClassInfo]\r\nIconResource={Ico.Name(one)},0\r\n", File.ReadAllText(Ini));
        Assert.Equal(Hidden, Get(Ini)); Assert.Equal(Hidden, Get(Path.Combine(folder, i.Icon!))); Assert.True(Get(folder).HasFlag(FileAttributes.ReadOnly)); Assert.Equal(time, Directory.GetLastWriteTimeUtc(folder));
        i = Put(i, two); Assert.Null(i.Before!.File); Assert.Equal(["desktop.ini", Ico.Name(two)], Files); // new colours, and one icon file
        Stamp.Undo(i); Assert.Empty(Files); Assert.Equal(FileAttributes.Directory, Get(folder)); Assert.Equal(time, Directory.GetLastWriteTimeUtc(folder));
    }
    [Theory, InlineData(false), InlineData(true)] public void AFolderWithItsOwnIconComesBackExactly(bool wide)
    {
        var text = "\r\n[.ShellClassInfo]\nLocalizedResourceName=@%SystemRoot%\\system32\\shell32.dll,-21770\r\niconfile = C:\\my\\\u00e9.ico\r\nIconIndex=3\r\nInfoTip=Hello\r\n[ViewState]\r\nIconFile=not this one\r\n\r\n";
        var own = wide ? [0xff, 0xfe, .. Encoding.Unicode.GetBytes(text)] : B(text); var time = new DateTime(2019, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.WriteAllBytes(Ini, own); File.SetLastWriteTimeUtc(Ini, time); marks[Ini] = FileAttributes.Hidden; marks[folder] = FileAttributes.Directory | FileAttributes.System;
        Assert.Equal("C:\\my\\\u00e9.ico", DesktopIni.Icon(own));
        var i = Put(Put(Fresh, one), two); var now = File.ReadAllBytes(Ini); var read = wide ? Encoding.Unicode.GetString(now, 2, now.Length - 2) : Encoding.Latin1.GetString(now);
        Assert.Equal($"\r\n[.ShellClassInfo]\r\nIconResource={Ico.Name(two)},0\r\nLocalizedResourceName=@%SystemRoot%\\system32\\shell32.dll,-21770\r\nInfoTip=Hello\r\n[ViewState]\r\nIconFile=not this one\r\n\r\n", read);
        Assert.Equal(FileAttributes.Directory | FileAttributes.System, Get(folder)); // the mark it had is enough
        marks[folder] = FileAttributes.Directory | FileAttributes.ReadOnly; // what Windows makes of it
        Stamp.Undo(i); Assert.Equal(own, File.ReadAllBytes(Ini)); Assert.Equal(FileAttributes.Hidden, Get(Ini)); Assert.Equal(time, File.GetLastWriteTimeUtc(Ini)); Assert.Equal(FileAttributes.Directory | FileAttributes.System, Get(folder)); Assert.Equal(["desktop.ini"], Files);
    }
    [Fact] public void ChangesOfOthersStay()
    {
        File.WriteAllBytes(Ini, B("[.ShellClassInfo]\r\nIconResource=a.ico,2\r\n")); var i = Put(Fresh, one);
        File.AppendAllText(Ini, "InfoTip=New\r\n"); var j = Put(i, two); Assert.Null(j.Written); Assert.Contains("InfoTip=New", File.ReadAllText(Ini));
        Stamp.Undo(j); Assert.Equal("[.ShellClassInfo]\r\nIconResource=a.ico,2\r\nInfoTip=New\r\n", File.ReadAllText(Ini)); Assert.True(Get(folder).HasFlag(FileAttributes.ReadOnly)); // still needed
    }
    [Fact] public void AnotherIconChosenLaterStays()
    {
        var i = Put(Fresh, one); File.WriteAllText(Ini, "[.ShellClassInfo]\r\nIconResource=theirs.ico,0\r\n"); Assert.False(FolderStamp.Wears(folder));
        Stamp.Undo(i); Assert.Contains("theirs.ico", File.ReadAllText(Ini)); Assert.Equal(["desktop.ini"], Files);
    }
    [Fact] public void ADeletedFileComesBack()
    {
        File.WriteAllBytes(Ini, B("[.ShellClassInfo]\r\nInfoTip=x\r\n")); var i = Put(Fresh, one); File.Delete(Ini); Stamp.Undo(i); Assert.Equal("[.ShellClassInfo]\r\nInfoTip=x\r\n", File.ReadAllText(Ini));
    }
    [Fact] public void AnIconOfAnotherTimbroIsNotAnOriginal()
    {
        Put(Fresh, one); var i = Put(Fresh, two); Assert.Null(i.Before!.File); Assert.Equal(0, i.Before.Marks); Stamp.Undo(i); Assert.Empty(Files); Assert.Equal(FileAttributes.Directory, Get(folder));
        File.WriteAllText(Ini, "[.ShellClassInfo]\r\nInfoTip=x\r\n"); marks[folder] = FileAttributes.Directory | FileAttributes.ReadOnly;
        Put(Fresh, one); i = Put(Fresh, two); Stamp.Undo(i); Assert.Equal("[.ShellClassInfo]\r\nInfoTip=x\r\n", File.ReadAllText(Ini)); Assert.True(Get(folder).HasFlag(FileAttributes.ReadOnly));
    }
    [Fact] public void ACrashHalfwayCanBeUndone()
    {
        File.WriteAllBytes(Ini, B("[.ShellClassInfo]\r\nInfoTip=x\r\n")); var (i, _) = FolderStamp.Plan(Fresh with { Before = Stamp.Keep(folder) }, one); // saved, and then nothing
        File.WriteAllBytes(Path.Combine(folder, i.Icon!), one); Stamp.Undo(i); Assert.Equal(["desktop.ini"], Files); Assert.Equal("[.ShellClassInfo]\r\nInfoTip=x\r\n", File.ReadAllText(Ini)); Assert.Equal(FileAttributes.Directory, Get(folder));
    }
    [Fact] public void FilesOfOthersAreNotTouched()
    {
        foreach (var n in new[] { "timbro-mine.ico", "timbro-0123456789ab.ico.bak", "other.ico" }) File.WriteAllText(Path.Combine(folder, n), "x");
        Stamp.Undo(Put(Fresh, one)); Assert.Equal(["other.ico", "timbro-0123456789ab.ico.bak", "timbro-mine.ico"], Files);
        File.WriteAllBytes(Ini, new byte[1_000_001]); Assert.Throws<IOException>(() => Stamp.Keep(folder));
    }
    [Fact] public void ReadingAnIni()
    {
        Assert.Equal(("x.dll", -5), DesktopIni.At(B("[.ShellClassInfo]\nIconResource=x.dll,-5"))); Assert.Equal(("x.dll", 3), DesktopIni.At(B("[.ShellClassInfo]\nIconFile=x.dll\nIconIndex=3"))); Assert.Equal((null, 0), DesktopIni.At(null));
        Assert.Null(DesktopIni.Icon(null)); Assert.Null(DesktopIni.Icon(B("[Other]\r\nIconResource=x.ico,0"))); Assert.Equal("x.ico", DesktopIni.Icon(B("[.shellclassinfo]\nICONRESOURCE = x.ico , -5")));
        Assert.Equal("y.ico", DesktopIni.Icon(B("[.ShellClassInfo]\r\nIconResource=y.ico"))); Assert.Equal("[Other]\r\nA=1\r\n[.ShellClassInfo]\r\nIconResource=i.ico,0\r\n", Encoding.Latin1.GetString(DesktopIni.With(B("[Other]\r\nA=1\r\n\r\n"), "i.ico")));
    }
    [Fact] public void IconFiles()
    {
        (int, byte[])[] all = [(16, [1]), (256, [2, 3])]; var f = Ico.Write(all); Assert.Equal<byte>([0, 0, 1, 0, 2, 0, 16, 16], f[..8]); Assert.Equal(0, f[22]);
        var back = Ico.Read(f); Assert.Equal([16, 256], back.Select(x => x.Size)); Assert.Equal<byte>([2, 3], back[1].Png);
        Assert.Empty(Ico.Read([])); Assert.Empty(Ico.Read(f[..30])); Assert.Empty(Ico.Read(f[..^1])); Assert.Empty(Ico.Read(B("hello there")));
        Assert.NotEqual(Ico.Name(one), Ico.Name(two)); Assert.True(Ico.Ours(Ico.Name(one))); Assert.True(Ico.Ours(@"C:\x\" + Ico.Name(one))); Assert.False(Ico.Ours("timbro.ico")); Assert.False(Ico.Ours(null));
    }
    [Fact] public void HandsOff()
    {
        var p = new Places { Profile = @"C:\Users\ada" };
        foreach (var no in new[] { @"C:\", "C:", @"D:\", @"\\nas\photos", @"C:\Windows", @"c:\windows\System32\", @"C:\Program Files\Thing", @"C:\Program Files (x86)", @"C:\ProgramData\x", @"C:\Users", @"C:\Users\ADA", @"C:\Users\ada\AppData\Roaming", @"C:\Users\Public", @"C:\Users\Public\Desktop", @"D:\$RECYCLE.BIN\S-1", @"D:\System Volume Information", @"\\?\C:\Windows\Temp", "C:/Windows",
            @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\A.lnk", @"C:\Users\Public\Desktop\A.lnk", @"C:\Users\ada\AppData\Roaming\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar\A.lnk", @"C:\Windows\A.lnk" }) Assert.NotNull(p.Refusal(no, "It"));
        foreach (var yes in new[] { @"C:\Users\ada\Downloads", @"C:\Users\ada\Desktop\Windows", @"C:\Windows old", @"D:\Games", @"\\nas\photos\2024", @"\\?\UNC\nas\photos\2024", @"C:\Users\Public\Documents\x", @"C:\Users\ada\Desktop\A.lnk", @"C:\Users\ada\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\A.lnk", @"D:\A.lnk" }) Assert.Null(p.Refusal(yes, "It"));
        Assert.Contains("administrator", p.Refusal(@"C:\Users\Public\Desktop\A.lnk", "A")); Assert.StartsWith("Fonts belongs", p.Refusal(@"C:\Windows\Fonts", "Fonts"));
    }
    [Fact] public void NamesAndSymbols()
    {
        Assert.Equal("Dive logs", new Item { Path = @"C:\a\Dive logs" }.Name); Assert.Equal("Notes 1.2", new Item { Path = @"C:\a\Notes 1.2.LNK" }.Name); Assert.Equal("v1.2", new Item { Path = @"C:\a\v1.2" }.Name); Assert.True(new Item { Path = "x.Lnk" }.IsShortcut);
        Assert.Equal("download", Symbols.For("Downloads")); Assert.Equal("water", Symbols.For("Dive logs")); Assert.Null(Symbols.For("xyz")); Assert.Equal(24, Symbols.All.Length);
        foreach (var n in new[] { "Downloads", "Documents", "Pictures", "Movies", "Music", "Desktop", "Code", "Projects", "Design", "Work", "Dives", "Travel", "Games", "Books", "Personal" }) Assert.Contains(Symbols.For(n), Symbols.All.Select(s => s.Id));
    }
    [Fact] public void SettingsAreKept()
    {
        int told = 0; var s = new Store<AppState>(folder); s.Changed += () => told++; var i = Put(Fresh, one) with { Symbol = "music" };
        s.Update(x => x with { KeepUp = true, Items = [i] }); s.Update(x => x with { KeepUp = true }); Assert.Equal(1, told);
        var t = new Store<AppState>(folder).State; Assert.True(t.KeepUp); Assert.Equal(i, t.Items[0]); Assert.Null(t.With(i with { Symbol = null }).Items[0].Symbol);
        File.WriteAllText(Path.Combine(folder, "state.json"), "{}"); Assert.Empty(new Store<AppState>(folder).State.Items);
        File.WriteAllText(Path.Combine(folder, "state.json"), "oops"); Assert.Empty(new Store<AppState>(folder).State.Items); Assert.Equal("oops", File.ReadAllText(Path.Combine(folder, "state.json.damaged")));
    }
    [Fact] public void TheOriginalSurvivesTheSettingsFile()
    {
        File.WriteAllBytes(Ini, [0xff, 0xfe, 1, 2, 200]); var b = Stamp.Keep(folder); var s = new Store<AppState>(folder); s.Update(x => x with { Items = [new Item { Path = folder, Before = b }] });
        var r = new Store<AppState>(folder).State.Items[0].Before!; Assert.Equal(b.File, r.File); Assert.Equal(b.FileTime, r.FileTime);
    }
}
