using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Kit;

namespace Timbro;

/// A .lnk file. It is only read and saved, never "resolved", so Windows doesn't go looking for a lost target.
sealed class Shortcut : IDisposable
{
    readonly Native.IShellLink link = (Native.IShellLink)new Native.ShellLink(); readonly string file;
    public Shortcut(string file, bool change = false) { this.file = file; ((IPersistFile)link).Load(file, change ? 0x12 /* write, others may not */ : 0x40 /* read, others may too */); }
    /// What it opens. Null for things that are not files, such as an app from the Store.
    public string? Target { get { var b = new StringBuilder(4096); return link.GetPath(b, b.Capacity, 0, 0) == 0 && b.Length > 0 ? Environment.ExpandEnvironmentVariables(b.ToString()) : null; } }
    public (string File, int Index) Icon
    {
        get { var b = new StringBuilder(4096); link.GetIconLocation(b, b.Capacity, out int i); return (b.ToString(), i); }
        set { link.SetIconLocation(value.File, value.Index); ((IPersistFile)link).Save(file, true); }
    }
    public void Dispose() => Marshal.FinalReleaseComObject(link);
}
