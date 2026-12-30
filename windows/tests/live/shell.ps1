# shell.ps1 <path> <picture.png>: asks Windows for the icon of a file or folder, 48 pixels wide, and saves it.
# A program of its own each time, because a running one may remember an older icon.
param($Path, $Picture)
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Shell {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Info { public IntPtr Icon; public int Index; public uint Attributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Type; }
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string p, uint a, ref Info i, uint size, uint flags);
  [DllImport("shell32.dll")] static extern int SHGetImageList(int which, ref Guid id, out IntPtr list);
  [DllImport("comctl32.dll")] static extern IntPtr ImageList_GetIcon(IntPtr list, int i, uint flags);
  [DllImport("ole32.dll")] static extern int CoInitialize(IntPtr p);
  public static IntPtr Icon(string p) { CoInitialize(IntPtr.Zero); var i = new Info(); SHGetFileInfo(p, 0, ref i, (uint)Marshal.SizeOf(typeof(Info)), 0x4000); var id = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"); IntPtr l; SHGetImageList(2, ref id, out l); return ImageList_GetIcon(l, i.Index, 1); }
}
'@
$icon = [System.Drawing.Icon]::FromHandle([Shell]::Icon($Path)); $b = New-Object System.Drawing.Bitmap 48, 48; $g = [System.Drawing.Graphics]::FromImage($b); $g.DrawIcon($icon, 0, 0); $g.Dispose(); $b.Save($Picture)
