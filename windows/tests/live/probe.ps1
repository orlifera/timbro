# Temporary: which way of telling makes the desktop show a folder's new icon at once?
Add-Type @'
using System; using System.IO; using System.Runtime.InteropServices;
public static class Probe {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Info { public IntPtr Icon; public int Index; public uint Attributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Type; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct S { public uint Size, Mask; public IntPtr Vid; public IntPtr Web; public uint cWeb; public IntPtr WebV; public IntPtr Tip; public uint cTip; public IntPtr Clsid; public uint Flags; public string Icon; public uint cIcon; public int Index; public IntPtr Logo; public uint cLogo; }
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string p, uint a, ref Info i, uint size, uint flags);
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetSetFolderCustomSettings(ref S s, string p, uint how);
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int e, uint f, string p, IntPtr n);
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHUpdateImage(string file, int index, uint flags, int image);
  public static int Api(string p, string icon, int index) { var s = new S { Mask = 0x10, Icon = icon, Index = index }; s.Size = (uint)Marshal.SizeOf(typeof(S)); return SHGetSetFolderCustomSettings(ref s, p, 2); }
  public static int Image(string p, out string file, out int index) { var i = new Info(); SHGetFileInfo(p, 0, ref i, (uint)Marshal.SizeOf(typeof(Info)), 0x1000); file = i.Name; index = i.Index; SHGetFileInfo(p, 0, ref i, (uint)Marshal.SizeOf(typeof(Info)), 0x4000); return i.Index; }
  public static void Tell(string p, int e) { SHChangeNotify(e, 0x3005, p, IntPtr.Zero); }
  public static void Update(string f, int i, int image) { SHUpdateImage(f, i, 0, image); }
}
'@
function PutIni($p, $text) { $i = "$p\desktop.ini"; if (Test-Path $i) { (Get-Item $i -Force).Attributes = 'Normal' }; if ($null -eq $text) { Remove-Item $i -Force; (Get-Item $p -Force).Attributes = 'Directory' } else { [IO.File]::WriteAllText($i, $text); (Get-Item $i -Force).Attributes = 'Hidden, System'; if (-not ((Get-Item $p -Force).Attributes -band 5)) { (Get-Item $p -Force).Attributes = 'Directory, ReadOnly' } } }
$pd = [Environment]::GetFolderPath('Desktop'); $ownText = "[.ShellClassInfo]`r`nIconResource=%SystemRoot%\system32\shell32.dll,-44`r`n"; $ways = 'a', 'b', 'c', 'd', 'e'
foreach ($m in $ways) { foreach ($k in 'P', 'O') { $f = "$pd\$k$m"; New-Item -ItemType Directory $f | Out-Null; if ($k -eq 'O') { PutIni $f $ownText } } }
foreach ($h in ([Win]::Of(0) | Where-Object { [Win]::Class($_) -notin 'Progman', 'WorkerW', 'Shell_TrayWnd' -and [Win]::Title($_) })) { [Win]::ShowWindow($h, 6) | Out-Null }
Start-Sleep 5; Picture 'probe-0' | Out-Null
$n = 0
foreach ($icon in -28, -16, $null) {
  $n++
  foreach ($m in $ways) { foreach ($k in 'P', 'O') {
    $f = "$pd\$k$m"; $time = (Get-Item $f -Force).LastWriteTimeUtc; $file = ''; $index = 0; $image = [Probe]::Image($f, [ref]$file, [ref]$index)
    $new = if ($icon) { "[.ShellClassInfo]`r`nIconResource=%SystemRoot%\system32\shell32.dll,$icon`r`n" } elseif ($k -eq 'O') { $ownText } else { $null }
    if ($m -eq 'c') { if ($icon) { "  api $k$n $([Probe]::Api($f, '%SystemRoot%\system32\shell32.dll', $icon)) $((Get-Item $f -Force).Attributes) $((Get-Content "$f\desktop.ini" -Force) -join ' / ')" } else { [Probe]::Api($f, $null, 0) | Out-Null; PutIni $f $new; [Probe]::Tell($f, 0x2000) } } else { PutIni $f $new }
    if ($m -ne 'b') { (Get-Item $f -Force).LastWriteTimeUtc = $time }
    if ($m -eq 'e') { [Probe]::Tell($f, 0x1000) }
    if ($m -ne 'c') { [Probe]::Tell($f, 0x2000) }
    if ($m -eq 'd') { [Probe]::Update($file, $index, $image); "  d $k$n was $file $index image $image" }
  } }
  Start-Sleep 5; Picture "probe-$n" | Out-Null
}
foreach ($m in $ways) { foreach ($k in 'P', 'O') { Remove-Item "$pd\$k$m" -Recurse -Force } }
Start-Sleep 2
