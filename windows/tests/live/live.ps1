. "$PSScriptRoot/kit.ps1"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class More {
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string m);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint b, string c, uint d);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string c, string t);
  /// The list of icons on the desktop, wherever Windows has put it.
  public static IntPtr DesktopList() {
    foreach (var c in new[] { "Progman", "WorkerW" }) for (IntPtr w = IntPtr.Zero; (w = FindWindowEx(IntPtr.Zero, w, c, null)) != IntPtr.Zero; ) { var v = FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null); if (v != IntPtr.Zero) return FindWindowEx(v, IntPtr.Zero, "SysListView32", null); }
    return IntPtr.Zero;
  }
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, int[] p);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr at, IntPtr size, uint t, uint pr);
  [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr at, IntPtr size, uint t);
  [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr p, IntPtr at, byte[] b, IntPtr n, IntPtr done);
  [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr at, byte[] b, IntPtr n, IntPtr done);
  /// Asks the list for the name and place of each icon. The answers go through memory of Explorer.
  public static int[] OnDesktop(string name) {
    var h = DesktopList(); uint pid; GetWindowThreadProcessId(h, out pid); var p = OpenProcess(0x38, false, pid); var at = VirtualAllocEx(p, IntPtr.Zero, (IntPtr)4096, 0x3000, 4);
    try {
      int n = (int)SendMessage(h, 0x1004, IntPtr.Zero, IntPtr.Zero);
      for (int i = 0; i < n; i++) {
        var item = new byte[88]; BitConverter.GetBytes(1).CopyTo(item, 0); BitConverter.GetBytes(i).CopyTo(item, 4); BitConverter.GetBytes((long)at + 512).CopyTo(item, 24); BitConverter.GetBytes(260).CopyTo(item, 32);
        WriteProcessMemory(p, at, item, (IntPtr)item.Length, IntPtr.Zero); int length = (int)SendMessage(h, 0x1073, (IntPtr)i, at); var text = new byte[520]; ReadProcessMemory(p, at + 512, text, (IntPtr)520, IntPtr.Zero);
        if (System.Text.Encoding.Unicode.GetString(text, 0, Math.Min(length, 259) * 2) != name) continue;
        var r = new byte[16]; WriteProcessMemory(p, at, r, (IntPtr)16, IntPtr.Zero); SendMessage(h, 0x100E, (IntPtr)i, at); ReadProcessMemory(p, at, r, (IntPtr)16, IntPtr.Zero);
        var o = new int[2]; ClientToScreen(h, o); var a = new int[4]; for (int k = 0; k < 4; k++) a[k] = BitConverter.ToInt32(r, 4 * k) + o[k % 2]; return a;
      }
      return null;
    } finally { VirtualFreeEx(p, at, IntPtr.Zero, 0x8000); CloseHandle(p); }
  }
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int e, uint f, string p, IntPtr n);
  public static void Look(string folder) { SHChangeNotify(0x1000, 0x1005, folder, IntPtr.Zero); }
  public static void Post(string m) { PostMessage((IntPtr)0xffff, RegisterWindowMessage(m), IntPtr.Zero, IntPtr.Zero); }
  public static void Wallpaper(string f) { SystemParametersInfo(0x14, 0, f, 3); }
}
'@
$A = [System.Windows.Automation.AutomationElement]; $T = [System.Windows.Automation.TreeScope]
function Named($root, $name) { $root.FindFirst($T::Descendants, (New-Object System.Windows.Automation.PropertyCondition $A::NameProperty, $name)) }
function Middle($e) { $r = $e.Current.BoundingRectangle; [int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2) }
function WindowOf($p) { [Win]::Of($p.Id) | Where-Object { [Win]::Title($_) -eq 'Timbro' } | Select-Object -First 1 }
# Clicks a control of the app with the mouse.
function Press($p, $name) { $e = Named ($A::FromHandle((WindowOf $p))) $name; if (-not $e) { throw "There is no '$name'" }; $x, $y = Middle $e; [Win]::Click($x, $y); Start-Sleep 2 }
# Left, top, right and bottom of an icon on the desktop.
function OnDesktop($name) {
  $r = [More]::OnDesktop($name); if (-not $r) { throw "There is no '$name' on the desktop" }; return $r
}
function IconAt($name) { $r = OnDesktop $name; [int](($r[0] + $r[2]) / 2), ($r[1] + 24) }
function Drag($from, $to) {
  [Win]::SetCursorPos($from[0], $from[1]) | Out-Null; Start-Sleep -Milliseconds 200; [Win]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
  foreach ($k in 1..25) { [Win]::SetCursorPos([int]($from[0] + ($to[0] - $from[0]) * $k / 25), [int]($from[1] + ($to[1] - $from[1]) * $k / 25)) | Out-Null; Start-Sleep -Milliseconds 30 }
  Start-Sleep -Milliseconds 400; [Win]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep 2
}
function ShellIcon($path, $name) { & pwsh -NoProfile -File "$PSScriptRoot/shell.ps1" $path "$Out/$name.png" | Out-Null; return New-Object System.Drawing.Bitmap "$Out/$name.png" }
function Near($c, $want, $by) { [math]::Abs($c.R - $want[0]) -le $by -and [math]::Abs($c.G - $want[1]) -le $by -and [math]::Abs($c.B - $want[2]) -le $by }
# Drawing an icon rounds, so the same one can differ by 1.
function Same($a, $b) { foreach ($x in 0..47) { foreach ($y in 0..47) { $c = $b.GetPixel($x, $y); $d = $a.GetPixel($x, $y); if (-not (Near $d ($c.R, $c.G, $c.B) 2) -or [math]::Abs($d.A - $c.A) -gt 2) { return $false } } }; return $true }
# The front of a folder of 48 pixels, low at the left, where no symbol is.
function Front48($b) { $b.GetPixel(6, 36) }
# How many pixels of the icon on the desktop have the colour of the front.
function Count($picture, $name, $want) {
  $r = OnDesktop $name; $n = 0
  for ($x = $r[0]; $x -lt $r[2]; $x++) { for ($y = $r[1]; $y -lt $r[3]; $y++) { if (Near $picture.GetPixel($x, $y) $want 14) { $n++ } } }; return $n
}
# How many pixels of an icon on the desktop are not the same in two pictures.
function Changed($a, $b, $name) {
  $r = OnDesktop $name; $n = 0
  for ($x = $r[0]; $x -lt $r[2]; $x++) { for ($y = $r[1]; $y -lt $r[1] + 52; $y++) { $c = $b.GetPixel($x, $y); if (-not (Near $a.GetPixel($x, $y) ($c.R, $c.G, $c.B) 12)) { $n++ } } }; return $n
}
# Whether an icon of a program has kept its shape and has the colours of the theme: how many of 100 full pixels are right.
# The colours for each 15th brightness were printed by the Mac app's code, for the palette with the golden accent.
$ramp = (15, 28, 45), (32, 42, 54), (50, 56, 63), (69, 71, 72), (88, 86, 81), (108, 101, 90), (129, 117, 99), (150, 133, 107), (172, 149, 116), (194, 166, 124), (204, 177, 137), (208, 186, 153), (211, 194, 169), (215, 203, 184), (218, 211, 199), (222, 219, 215), (225, 228, 230), (228, 236, 246)
function Tinted($old, $new) {
  $all = 0; $good = 0
  foreach ($x in 0..47) { foreach ($y in 0..47) {
    $o = $old.GetPixel($x, $y); $n = $new.GetPixel($x, $y); if ([math]::Abs($o.A - $n.A) -gt 6) { return 0 }; if ($o.A -lt 250) { continue }
    $v = (0.299 * $o.R + 0.587 * $o.G + 0.114 * $o.B) / 15; $i = [math]::Min(16, [math]::Floor($v)); $k = $v - $i; $want = 0..2 | ForEach-Object { $ramp[$i][$_] + ($ramp[$i + 1][$_] - $ramp[$i][$_]) * $k }
    $all++; if (Near $n $want 8) { $good++ }
  } }
  if ($all -lt 200) { return 0 }; return [int](100 * $good / $all)
}
# Everything that must come back.
function Look($folder) { $i = "$folder\desktop.ini"; $f = Get-Item $folder -Force; $o = @("$($f.Attributes)", "$($f.LastWriteTimeUtc.Ticks)"); if (Test-Path $i) { $g = Get-Item $i -Force; $o += "$($g.Attributes)", "$($g.LastWriteTimeUtc.Ticks)", (Get-FileHash $i).Hash }; $o += (Get-ChildItem $folder -Force).Name; return $o -join ' | ' }
function LookLink($f) { $g = Get-Item $f -Force; "$($g.Attributes) | $($g.LastWriteTimeUtc.Ticks) | $((Get-FileHash $f).Hash)" }
function IconOf($f) { (New-Object -ComObject WScript.Shell).CreateShortcut($f).IconLocation }

$gold = "$Root/windows/tests/Core.Tests/palette.json"; $blue = "$Out/blue.json"; (Get-Content $gold -Raw).Replace('#caac7f', '#7fb0ca') | Set-Content $blue
Snapshot 'window-light' '{}' @{ TIMBRO_LOOK = 'light'; TIMBRO_TAVOLOZZA = $gold }
Snapshot 'window-dark' '{}' @{ TIMBRO_LOOK = 'dark'; TIMBRO_TAVOLOZZA = $gold }
Snapshot 'shortcut-light' '{}' @{ TIMBRO_LOOK = 'light'; TIMBRO_SHOW = 'shortcut'; TIMBRO_TAVOLOZZA = $gold }
Snapshot 'problem-dark' '{}' @{ TIMBRO_LOOK = 'dark'; TIMBRO_SHOW = 'problem'; TIMBRO_TAVOLOZZA = $blue }
Snapshot 'empty-light' '{}' @{ TIMBRO_LOOK = 'light'; TIMBRO_SHOW = 'empty'; TIMBRO_TAVOLOZZA = $gold }
Snapshot 'empty-dark' '{}' @{ TIMBRO_LOOK = 'dark'; TIMBRO_SHOW = 'empty'; TIMBRO_TAVOLOZZA = $gold }
Snapshot 'sheet' '{}' @{ TIMBRO_SHOW = 'sheet'; TIMBRO_TAVOLOZZA = $gold }

# Real things on the desktop: a plain folder, one with an icon and marks of its own, and two shortcuts.
$desk = [Environment]::GetFolderPath('Desktop'); $menu = [Environment]::GetFolderPath('Programs'); $plain = "$desk\Projects"; $own = "$desk\Dive logs"; $link = "$desk\Notes.lnk"; $start = "$menu\Editor.lnk"
New-Item -ItemType Directory $plain, $own | Out-Null; 'x' | Set-Content "$plain\a.txt"
[IO.File]::WriteAllText("$own\desktop.ini", "[.ShellClassInfo]`r`nIconResource=%SystemRoot%\system32\shell32.dll,-44`r`nInfoTip=Every dive`r`n[ViewState]`r`nMode=`r`n", [Text.Encoding]::Unicode)
(Get-Item "$own\desktop.ini").LastWriteTimeUtc = '2020-02-03T04:05:06Z'; (Get-Item "$own\desktop.ini").Attributes = 'Hidden'; (Get-Item $own).Attributes = 'Directory, System'
$w = New-Object -ComObject WScript.Shell
$s = $w.CreateShortcut($link); $s.TargetPath = "$env:windir\system32\notepad.exe"; $s.IconLocation = '%SystemRoot%\system32\shell32.dll,23'; $s.Save()
$s = $w.CreateShortcut($start); $s.TargetPath = "$env:windir\system32\notepad.exe"; $s.Arguments = '/a b'; $s.Save()
foreach ($h in ([Win]::Of(0) | Where-Object { [Win]::Class($_) -notin 'Progman', 'WorkerW', 'Shell_TrayWnd' -and [Win]::Title($_) })) { [Win]::ShowWindow($h, 6) | Out-Null }
# Explorer on this machine can miss what a script makes.
[More]::Look($desk); Check 'the desktop shows the new things' (Until 40 { [More]::OnDesktop('Projects') -and [More]::OnDesktop('Dive logs') -and [More]::OnDesktop('Notes') }); Start-Sleep 5
$was = @{ plain = Look $plain; own = Look $own; link = LookLink $link; start = LookLink $start }; $iconWas = @{ link = IconOf $link; start = IconOf $start }
$p0 = ShellIcon $plain 'shell-plain-before'; $o0 = ShellIcon $own 'shell-own-before'; $l0 = ShellIcon $link 'shell-link-before'; $s0 = ShellIcon $start 'shell-start-before'
$desk0 = Picture 'desktop-before'
# The front at the height that is looked at, from the tones of the Mac app: 83% of the way from the top to the bottom colour.
$gold48 = 190, 158, 110; $blue48 = 119, 172, 200

$live = "$Out/live-palette.json"; Copy-Item $gold $live
$seed = @{ items = @(@{ path = $own; symbol = 'water' }, @{ path = $link }, @{ path = $start }) } | ConvertTo-Json -Depth 5
$app = StartApp 'stamp' $seed @{ TIMBRO_TAVOLOZZA = $live; TIMBRO_ONLY = "$desk;$menu;$env:PUBLIC"; TIMBRO_PANEL = '1'; TIMBRO_LOOK = 'dark' }
function State { Get-Content "$($app.Data)/state.json" -Raw | ConvertFrom-Json }
Check 'the window opens' (Until 20 { [bool](WindowOf $app) }); $h = WindowOf $app; [Win]::MoveWindow($h, 320, 20, 700, 640, $true) | Out-Null; Start-Sleep 2
Drag (IconAt 'Projects') @(500, 560)
Check 'a folder dropped on the window is added, with its symbol' (@(State).items.Where({ $_.path -eq $plain -and $_.symbol -eq 'tools' }).Count -eq 1)
$public = Get-ChildItem "$env:PUBLIC\Desktop\*.lnk" | Select-Object -First 1
if ($public) { Drag (IconAt $public.BaseName) @(500, 560); Check 'a shortcut for everyone is left out' (@(State).items.Count -eq 4 -and [bool](Named ($A::FromHandle($h)) "$($public.BaseName) is a shortcut for everyone who uses this PC. Only an administrator can change it, so Timbro leaves it alone.")) }
Picture 'window-preview' | Out-Null
Check 'nothing changes before the stamp' ((Look $plain) -eq $was.plain -and (Look $own) -eq $was.own -and (LookLink $link) -eq $was.link -and (LookLink $start) -eq $was.start)

Press $app 'Stamp all'; Start-Sleep 2; Picture 'window-stamped' | Out-Null
"  desktop.ini of the plain folder: $((Get-Content "$plain\desktop.ini" -Force) -join ' / '), folder $((Get-Item $plain -Force).Attributes)"
$b = ShellIcon $plain 'shell-plain-stamped'; Check 'Windows shows the new icon of a plain folder' (Near (Front48 $b) $gold48 10) (Front48 $b)
$b = ShellIcon $own 'shell-own-stamped'; Check 'and of a folder that had its own' (Near (Front48 $b) $gold48 10) (Front48 $b)
$b = ShellIcon $link 'shell-link-stamped'; $k = Tinted $l0 $b; Check "the shortcut on the desktop has its icon in the new colours: $k%" ($k -ge 95 -and -not (Same $b $l0) -and (IconOf $link) -match 'timbro-[0-9a-f]{12}\.ico,0$') (IconOf $link)
$b = ShellIcon $start 'shell-start-stamped'; $k = Tinted $s0 $b; Check "the one in the Start menu too, and it opens the same: $k%" ($k -ge 95 -and -not (Same $b $s0) -and (IconOf $start) -match 'timbro-[0-9a-f]{12}\.ico,0$' -and $w.CreateShortcut($start).Arguments -eq '/a b') (IconOf $start)
$ini = Get-Content "$own\desktop.ini" -Force -Raw; Check 'the rest of its desktop.ini stays' ($ini -match 'InfoTip=Every dive' -and $ini -match '\[ViewState\]' -and $ini -notmatch 'shell32')
Check 'desktop.ini and the icon are hidden' (@(Get-ChildItem $plain).Count -eq 1 -and @(Get-ChildItem $plain -Force).Count -eq 3)
[Win]::ShowWindow($h, 6) | Out-Null; Start-Sleep 3; $d = Picture 'desktop-stamped'; $k = Changed $desk0 $d 'Notes'; Check 'the desktop shows it: Notes' ($k -gt 1000 -and $k -lt 2300) "$k pixels differ"
foreach ($n in 'Projects', 'Dive logs') { $k = Count $d $n $gold48; $k0 = Count $desk0 $n $gold48; Check "the desktop shows it: $n" ($k -gt 250 -and $k -lt 1800 -and $k0 -lt 100) "$k pixels, before $k0" }

[Win]::ShowWindow($h, 9) | Out-Null; Start-Sleep 1; $old = (Get-ChildItem "$plain\timbro-*.ico" -Force).Name; Press $app 'Music'; $new = @(Get-ChildItem "$plain\timbro-*.ico" -Force).Name
$b = ShellIcon $plain 'shell-plain-music'; $d = New-Object System.Drawing.Bitmap "$Out/shell-plain-stamped.png"
Check 'another symbol, one click, and the folder has it' (@((State).items.Where({ $_.path -eq $plain }))[0].symbol -eq 'music' -and @($new).Count -eq 1 -and $new -ne $old -and (Near (Front48 $b) $gold48 10) -and -not (Same $b $d)) "$old, $new"
Press $app 'Keep up with the colours'; Check 'the switch is saved' ((State).keepUp -eq $true)
Copy-Item $blue "$live.new"; Move-Item "$live.new" $live -Force; [More]::Post('app.tavolozza.palette'); Start-Sleep 4
$b = ShellIcon $plain 'shell-plain-blue'; Check 'new colours from Tavolozza reach the folder' (Near (Front48 $b) $blue48 10) (Front48 $b)
Check 'one icon file, not two' (@(Get-ChildItem "$plain\timbro-*.ico" -Force).Count -eq 1); Picture 'window-blue' | Out-Null
[Win]::ShowWindow($h, 6) | Out-Null; Start-Sleep 3; $d = Picture 'desktop-blue'; $k = Count $d 'Projects' $blue48; Check 'and the desktop' ($k -gt 250 -and $k -lt 1800) "$k pixels"

[Win]::ShowWindow($h, 9) | Out-Null; Start-Sleep 1; Press $app 'Restore all'; Start-Sleep 2
Check 'undo: the plain folder is exactly as before' ((Look $plain) -eq $was.plain) "$(Look $plain)  WAS  $($was.plain)"
Check 'undo: desktop.ini, marks and dates of the other are exactly as before' ((Look $own) -eq $was.own) "$(Look $own)  WAS  $($was.own)"
Check 'undo: both shortcuts are exactly as before' ((LookLink $link) -eq $was.link -and (LookLink $start) -eq $was.start -and (IconOf $link) -eq $iconWas.link -and (IconOf $start) -eq $iconWas.start) "$(LookLink $link)  WAS  $($was.link)"
$x = @((ShellIcon $plain 'shell-plain-after'), (ShellIcon $own 'shell-own-after'), (ShellIcon $link 'shell-link-after'), (ShellIcon $start 'shell-start-after'))
Check 'undo: Windows shows the old icons' ((Same $x[0] $p0) -and (Same $x[1] $o0) -and (Same $x[2] $l0) -and (Same $x[3] $s0))
Check 'undo: nothing is left in the data folder' (@(Get-ChildItem "$($app.Data)/Icons", "$($app.Data)/Icons before Timbro" -File).Count -eq 0)
[Win]::ShowWindow($h, 6) | Out-Null; Start-Sleep 3; $d = Picture 'desktop-after'; foreach ($n in 'Projects', 'Dive logs', 'Notes') { $k = Changed $desk0 $d $n; Check "undo: the desktop looks as before: $n" ($k -lt 40) "$k pixels differ" }
TrayPicture $app 'tray'; StopApp $app

# Folders of Windows are refused even when the list names them.
$app = StartApp 'system' (@{ items = @(@{ path = "$env:windir\Web" }) } | ConvertTo-Json -Depth 5) @{ TIMBRO_ONLY = $env:windir; TIMBRO_PANEL = '1'; TIMBRO_TAVOLOZZA = $gold; TIMBRO_LOOK = 'light' }; Start-Sleep 3
Press $app 'Stamp'; Check 'a folder of Windows is refused' (-not (Test-Path "$env:windir\Web\desktop.ini") -and [bool](Named ($A::FromHandle((WindowOf $app))) 'Web belongs to Windows or to a program, so Timbro leaves it alone.')); Picture 'window-refused' | Out-Null; StopApp $app

# Without Tavolozza, the colours come from the wallpaper.
$b = New-Object System.Drawing.Bitmap 1024, 768; $g = [System.Drawing.Graphics]::FromImage($b); $g.Clear([System.Drawing.Color]::FromArgb(20, 60, 45)); $g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(70, 200, 120))), 600, 0, 424, 768); $g.Dispose(); $b.Save("$Out/meadow.png")
$app = StartApp 'wallpaper' (@{ keepUp = $true; items = @(@{ path = $plain; symbol = 'leaf' }) } | ConvertTo-Json -Depth 5) @{ TIMBRO_ONLY = $desk; TIMBRO_PANEL = '1'; TIMBRO_TAVOLOZZA = "$Out/none.json"; TIMBRO_LOOK = 'dark' }; Start-Sleep 3
Press $app 'Stamp'; $c0 = Front48 (ShellIcon $plain 'shell-wallpaper-1'); [More]::Wallpaper("$Out\meadow.png")
Check 'a new wallpaper is noticed' (Until 15 { Select-String -Path "$($app.Data)/log.txt" -Pattern 'colours of meadow' -Quiet }); Start-Sleep 3
$c = Front48 (ShellIcon $plain 'shell-wallpaper-2'); Check 'and the folder turns green' ($c.G -gt $c.R + 40 -and $c.G -gt $c.B + 15 -and $c.G -lt 230) "$c, before $c0"
Picture 'window-meadow' | Out-Null; Press $app 'Remove'; Check 'Remove takes it off the list with its old icon back' (@((State).items).Count -eq 0 -and (Look $plain) -eq $was.plain) (Look $plain); StopApp $app
LikeAPerson
Finish
