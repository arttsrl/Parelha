using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Parelha.Capture;
using Parelha.Interop;
using Parelha.Rendering;
using Parelha.Resources;

namespace Parelha.UI;

/// <summary>
/// Overlay de diagnóstico (F3): FPS de cada fonte, FPS da composição e tempo desde o último quadro.
/// É uma janela própria do Parelha por cima da tela cheia (não é filha do HwndHost, então não
/// sofre o "airspace") e não rouba o foco nem captura o mouse.
/// </summary>
public partial class DiagnosticsOverlay : Window
{
    private readonly SourceManager _manager;
    private readonly PreviewRenderer _renderer;
    private readonly NativeMethods.RECT _monitor;
    private readonly DispatcherTimer _timer;

    internal DiagnosticsOverlay(SourceManager manager, PreviewRenderer renderer, NativeMethods.RECT monitor)
    {
        InitializeComponent();
        _manager = manager;
        _renderer = renderer;
        _monitor = monitor;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Update();
        _timer.Start();
        Update();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Sem foco e transparente ao mouse; canto superior esquerdo do monitor (em pixels).
        var hwnd = new WindowInteropHelper(this).Handle;
        long ex = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        ex |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, (IntPtr)ex);

        NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST,
            _monitor.Left + 16, _monitor.Top + 16, 0, 0,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | 0x0001 /* SWP_NOSIZE */);
    }

    private void Update()
    {
        var sb = new StringBuilder();
        sb.AppendLine(Strings.DiagTitle);
        sb.AppendLine($"{Strings.DiagComposition}: {_renderer.RenderFps.Fps,6:0.0} FPS");

        int n = 1;
        foreach (var s in _manager.Snapshot())
        {
            double since = s.Fps.SecondsSinceLast;
            string sinceText = double.IsPositiveInfinity(since) ? "—" : $"{since:0.0} s";
            string title = s.Window.Title.Length > 28 ? s.Window.Title[..28] + "…" : s.Window.Title;
            string state = SourceStateText.Of(s.RefreshState(), s.ErrorMessage);
            sb.AppendLine($"{n}  {state,-12}  {s.Fps.Fps,6:0.0} FPS  quadro há {sinceText,-7} {title}");
            n++;
        }

        Text.Text = sb.ToString().TrimEnd();
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
