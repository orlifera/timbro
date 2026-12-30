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

function MakeIco($file, $color) {
  $b = New-Object System.Drawing.Bitmap 48, 48; $g = [System.Drawing.Graphics]::FromImage($b); $g.Clear($color); $g.Dispose(); $m = New-Object IO.MemoryStream; $b.Save($m, [System.Drawing.Imaging.ImageFormat]::Png); $p = $m.ToArray()
  $o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o; foreach ($v in 0, 1, 1) { $w.Write([uint16]$v) }; $w.Write([byte]48); $w.Write([byte]48); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([int]$p.Length); $w.Write([int]22); $w.Write([byte[]]$p); [IO.File]::WriteAllBytes($file, $o.ToArray())
}
function Mark($f, $a) { (Get-Item $f -Force).Attributes = $a }
function WriteIni($p, $text) { $i = "$p\desktop.ini"; if (Test-Path $i) { Mark $i 'Normal' }; [IO.File]::WriteAllText($i, $text); Mark $i 'Hidden, System'; if (-not ((Get-Item $p -Force).Attributes -band 5)) { Mark $p 'Directory, ReadOnly' } }
$pd = [Environment]::GetFolderPath('Desktop'); $ownText = "[.ShellClassInfo]`r`nIconResource=%SystemRoot%\system32\shell32.dll,-44`r`n"; $ways = 'f', 'g', 'h', 'i', 'j', 'k', 'l'; New-Item -ItemType Directory "$Out/away" | Out-Null; $away = (Resolve-Path "$Out/away").Path
foreach ($m in $ways) { foreach ($k in 'P', 'O') { $f = "$pd\$k$m"; New-Item -ItemType Directory $f | Out-Null; if ($k -eq 'O') { WriteIni $f $ownText } } }
foreach ($h in ([Win]::Of(0) | Where-Object { [Win]::Class($_) -notin 'Progman', 'WorkerW', 'Shell_TrayWnd' -and [Win]::Title($_) })) { [Win]::ShowWindow($h, 6) | Out-Null }
Start-Sleep 5; Picture 'probe-0' | Out-Null
$n = 0; $colors = [System.Drawing.Color]::Red, [System.Drawing.Color]::Lime
foreach ($step in 'red', 'lime', 'undo') {
  $n++
  foreach ($m in $ways) { foreach ($k in 'P', 'O') {
    $f = "$pd\$k$m"; $time = (Get-Item $f -Force).LastWriteTimeUtc; $file = ''; $index = 0; $image = [Probe]::Image($f, [ref]$file, [ref]$index); $at = if ($m -eq 'h') { "$away\$k" } else { "$f\" }; $name = "timbro-$step.ico"; $ref = if ($m -eq 'h') { "$at$name" } else { $name }
    if ($step -ne 'undo') {
      $ini = "[.ShellClassInfo]`r`nIconResource=$ref,0`r`n"
      if ($m -eq 'j') { WriteIni $f $ini }
      MakeIco "$at$name" $colors[$n - 1]; Mark "$at$name" 'Hidden, System'
      if ($m -eq 'l') { Start-Sleep -Milliseconds 1500 }
      if ($m -eq 'g') { $r = [Probe]::Api($f, $ref, 0); "  api $k$n $r $((Get-Item $f -Force).Attributes) $((Get-Content "$f\desktop.ini" -Force) -join ' / ')" } elseif ($m -ne 'j') { WriteIni $f $ini }
      if ($n -eq 2 -and $m -ne 'h') { Remove-Item "$f\timbro-red.ico" -Force }
    } else {
      if ($m -eq 'g') { [Probe]::Api($f, $null, 0) | Out-Null }
      if ($k -eq 'O') { WriteIni $f $ownText } else { Remove-Item "$f\desktop.ini" -Force -ErrorAction Ignore; Mark $f 'Directory' }
      if ($m -ne 'h') { Remove-Item "$f\timbro-lime.ico" -Force }
    }
    (Get-Item $f -Force).LastWriteTimeUtc = $time
    if ($m -eq 'k') { $was = (Get-Item $f -Force).Attributes; Mark $f 'Directory'; [Probe]::Tell($f, 0x2000); Start-Sleep -Milliseconds 700; Mark $f $was }
    if ($m -ne 'g') { [Probe]::Tell($f, 0x2000) }
    if ($m -eq 'i') { [Probe]::Update($file, $index, $image) }
  } }
  Start-Sleep 6; $q = Picture "probe-$n"
  "  $step " + (($ways | ForEach-Object { $m = $_; 'P', 'O' | ForEach-Object { $r = [More]::OnDesktop("$_$m"); $c = $q.GetPixel([int](($r[0] + $r[2]) / 2), $r[1] + 28); "$_$m=$($c.R),$($c.G),$($c.B)" } }) -join '  ')
}
