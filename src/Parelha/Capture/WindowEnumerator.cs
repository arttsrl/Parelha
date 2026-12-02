using System.Diagnostics;
using System.Text;
using Parelha.Interop;

namespace Parelha.Capture;

/// <summary>Lista as janelas candidatas à captura (visíveis, com título, fora o próprio processo).</summary>
public static class WindowEnumerator
{
    public static List<WindowInfo> GetCapturableWindows()
    {
        var result = new List<WindowInfo>();
        uint ownPid = (uint)Environment.ProcessId;

        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hwnd))
                return true;

            int len = NativeMethods.GetWindowTextLengthW(hwnd);
            if (len <= 0)
                return true;

            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            bool isToolWindow = (exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0
                                && (exStyle & NativeMethods.WS_EX_APPWINDOW) == 0;
            if (isToolWindow)
                return true;

            if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0
                && cloaked != 0)
                return true;

            NativeMethods.GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == ownPid)
                return true;

            var sb = new StringBuilder(len + 1);
            NativeMethods.GetWindowTextW(hwnd, sb, sb.Capacity);

            result.Add(new WindowInfo(hwnd, sb.ToString(), GetProcessName(pid), pid));
            return true;
        }, IntPtr.Zero);

        return result;
    }

    private static string GetProcessName(uint pid)
    {
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return process.ProcessName;
        }
        catch
        {
            return "?";
        }
    }
}
