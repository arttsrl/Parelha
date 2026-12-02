using System.Runtime.InteropServices;
using System.Windows.Interop;
using Parelha.Interop;

namespace Parelha.UI;

/// <summary>
/// Hospeda um HWND filho onde o renderer D3D11 cria a swap chain.
/// Atenção (airspace): controles WPF não desenham por cima deste elemento — por isso as
/// divisórias são desenhadas pelo renderer e o mouse é tratado aqui, no próprio HWND.
/// </summary>
public sealed class PreviewHost : HwndHost
{
    public IntPtr ChildHandle { get; private set; }

    /// <summary>Editor das divisórias (definido pela janela principal).</summary>
    public LayoutEditor? Editor { get; set; }

    /// <summary>Disparado quando o HWND filho existe e a swap chain pode ser criada.</summary>
    public event Action<IntPtr>? HandleReady;

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        ChildHandle = NativeMethods.CreateWindowExW(
            0, "static", "", NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE
                            | NativeMethods.WS_CLIPCHILDREN | NativeMethods.WS_CLIPSIBLINGS
                            | NativeMethods.SS_NOTIFY,
            0, 0, 16, 16, hwndParent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

        HandleReady?.Invoke(ChildHandle);
        return new HandleRef(this, ChildHandle);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        NativeMethods.DestroyWindow(hwnd.Handle);
        ChildHandle = IntPtr.Zero;
    }

    protected override IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        var editor = Editor;
        if (editor is null)
            return base.WndProc(hwnd, msg, wParam, lParam, ref handled);

        NativeMethods.GetClientRect(hwnd, out var rect);
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;

        switch (msg)
        {
            case NativeMethods.WM_LBUTTONDOWN:
                if (editor.MouseDown(SignedLow(lParam), SignedHigh(lParam), width, height))
                {
                    NativeMethods.SetCapture(hwnd);
                    handled = true;
                }
                break;

            case NativeMethods.WM_MOUSEMOVE:
                if (editor.IsDragging)
                {
                    editor.MouseMove(SignedLow(lParam), SignedHigh(lParam), width, height);
                    handled = true;
                }
                break;

            case NativeMethods.WM_LBUTTONUP:
                if (editor.IsDragging)
                {
                    editor.MouseUp();
                    NativeMethods.ReleaseCapture();
                    handled = true;
                }
                break;

            case NativeMethods.WM_SETCURSOR:
                NativeMethods.GetCursorPos(out var pt);
                NativeMethods.ScreenToClient(hwnd, ref pt);
                int cursorId = editor.CursorAt(pt.X, pt.Y, width, height) switch
                {
                    EditCursor.ResizeHorizontal => NativeMethods.IDC_SIZEWE,
                    EditCursor.ResizeVertical => NativeMethods.IDC_SIZENS,
                    _ => NativeMethods.IDC_ARROW
                };
                NativeMethods.SetCursor(NativeMethods.LoadCursorW(IntPtr.Zero, (IntPtr)cursorId));
                handled = true;
                return (IntPtr)1;
        }

        return base.WndProc(hwnd, msg, wParam, lParam, ref handled);
    }

    private static int SignedLow(IntPtr lParam) => (short)(lParam.ToInt64() & 0xFFFF);
    private static int SignedHigh(IntPtr lParam) => (short)((lParam.ToInt64() >> 16) & 0xFFFF);
}
