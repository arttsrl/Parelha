using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Parelha.Capture;
using Parelha.Interop;
using Parelha.Layout;
using Parelha.Rendering;

namespace Parelha.UI;

/// <summary>
/// Mosaico em tela cheia: janela sem borda, sempre por cima, cobrindo exatamente o monitor
/// (posicionada em pixels, sem depender de escala/DPI). ESC sai; F3 alterna o diagnóstico.
/// Tem seu próprio renderer, ligado às mesmas fontes e ao mesmo layout da janela principal.
/// </summary>
public partial class FullscreenWindow : Window
{
    private readonly GraphicsDevice _gfx;
    private readonly SourceManager _manager;
    private readonly CompositionState _composition;
    private readonly NativeMethods.RECT _bounds;
    private PreviewRenderer? _renderer;
    private DiagnosticsOverlay? _overlay;

    internal FullscreenWindow(GraphicsDevice gfx, SourceManager manager, CompositionState composition, NativeMethods.RECT monitorBounds)
    {
        InitializeComponent();
        _gfx = gfx;
        _manager = manager;
        _composition = composition;
        _bounds = monitorBounds;

        Host.HandleReady += hwnd => _renderer = new PreviewRenderer(_gfx, _manager, _composition, hwnd);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Posição e tamanho exatos do monitor, em pixels.
        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST,
            _bounds.Left, _bounds.Top, _bounds.Right - _bounds.Left, _bounds.Bottom - _bounds.Top,
            NativeMethods.SWP_SHOWWINDOW);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
        else if (e.Key == Key.F3 || e.Key == Key.D)   // D: atalho para teclados em que F3 exige Fn
        {
            ToggleOverlay();
            e.Handled = true;
        }
    }

    private void ToggleOverlay()
    {
        if (_overlay is not null)
        {
            _overlay.Close();
            _overlay = null;
            return;
        }

        if (_renderer is null)
            return;

        _overlay = new DiagnosticsOverlay(_manager, _renderer, _bounds);
        _overlay.Show();
        Activate();   // o foco continua na tela cheia (ESC/F3 seguem funcionando)
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _overlay?.Close();
        _overlay = null;
        _renderer?.Dispose();
        _renderer = null;
    }
}
