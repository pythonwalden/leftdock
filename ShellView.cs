using System;
using System.Runtime.InteropServices;
public class ShellView
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")]
    public static extern bool ShowWindowAsync(IntPtr w, int n);
    public static IntPtr List()
    {
        foreach (string c in new[] { "Progman", "WorkerW" })
        {
            IntPtr p = IntPtr.Zero;
            while ((p = FindWindowEx(IntPtr.Zero, p, c, null)) != IntPtr.Zero)
            {
                var d = FindWindowEx(p, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (d != IntPtr.Zero)
                    return FindWindowEx(d, IntPtr.Zero, "SysListView32", null);
            }
        }
        return IntPtr.Zero;
    }
}
