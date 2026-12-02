using System.Runtime.InteropServices;
using Parelha.Diagnostics;
using Parelha.Interop;
using Parelha.Layout;
using Parelha.Rendering;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using WinRT;

namespace Parelha.Capture;

/// <summary>
/// Captura uma janela (HWND) via Windows Graphics Capture. Cada quadro é copiado (GPU → GPU)
/// para uma textura própria da fonte, porque o frame pool recicla seus buffers.
/// Nada passa pela CPU. Regra de locks: nunca segurar _textureLock durante chamadas ao renderer/D3D
/// feitas por outras threads (ver WithTexture).
/// </summary>
public sealed class CaptureSource : IDisposable
{
    private readonly GraphicsDevice _gfx;
    private readonly object _textureLock = new();
    private readonly Action? _onFrame;

    private GraphicsCaptureItem? _item;
    private Direct3D11CaptureFramePool? _pool;
    private GraphicsCaptureSession? _session;
    private SizeInt32 _poolSize;
    private bool _disposed;

    private ID3D11Texture2D? _texture;
    private ID3D11ShaderResourceView? _srv;

    public WindowInfo Window { get; }
    public FpsCounter Fps { get; } = new();
    public SourceState State { get; private set; } = SourceState.Idle;
    public string? ErrorMessage { get; private set; }

    /// <summary>Encaixe e recorte desta fonte. A UI troca o objeto inteiro; o renderer só lê.</summary>
    public volatile SourceSettings Settings = SourceSettings.Default;

    public int Width { get; private set; }
    public int Height { get; private set; }

    public CaptureSource(GraphicsDevice gfx, WindowInfo window, Action? onFrame = null)
    {
        _gfx = gfx;
        Window = window;
        _onFrame = onFrame;
    }

    /// <summary>Inicia a captura numa thread MTA (mesmo apartamento do IDirect3DDevice e do FrameArrived).</summary>
    public void Start() => Task.Run(StartCore).GetAwaiter().GetResult();

    private void StartCore()
    {
        try
        {
            _item = CreateItemForWindow(Window.Handle);
            _item.Closed += OnItemClosed;

            _poolSize = _item.Size;
            _pool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                _gfx.WinRtDevice, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, _poolSize);
            _pool.FrameArrived += OnFrameArrived;

            _session = _pool.CreateCaptureSession(_item);
            _session.IsCursorCaptureEnabled = false;   // regra do projeto: sem cursor
            _session.StartCapture();

            State = SourceState.NoFrames;              // vira Capturing no primeiro quadro
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            State = SourceState.Error;
            Cleanup();
        }
    }

    /// <summary>
    /// Atualiza o estado a partir do que se observa (chamado periodicamente pela UI):
    /// fechada, minimizada, sem quadros ou capturando.
    /// </summary>
    public SourceState RefreshState()
    {
        if (State is SourceState.Error or SourceState.Closed or SourceState.Idle)
            return State;

        if (!NativeMethods.IsWindow(Window.Handle))
            return State = SourceState.Closed;

        if (NativeMethods.IsIconic(Window.Handle))
            return State = SourceState.Minimized;

        State = Fps.SecondsSinceLast < 1.5 ? SourceState.Capturing : SourceState.NoFrames;
        return State;
    }

    /// <summary>
    /// Executa <paramref name="draw"/> com a textura atual da fonte (sob lock, para a
    /// thread de captura não recriá-la durante o desenho). Retorna false se ainda não há quadro.
    /// </summary>
    public bool WithTexture(Action<ID3D11ShaderResourceView, int, int> draw)
    {
        ID3D11ShaderResourceView srv;
        int width, height;

        // O lock só protege a troca da textura. NÃO pode ficar preso durante chamadas D3D:
        // o callback de captura (que segura o lock do device internamente) espera por este
        // lock, e o render esperaria pelo device → deadlock (visto na Fase 2 com 3 fontes).
        lock (_textureLock)
        {
            if (_srv is null)
                return false;
            srv = _srv.QueryInterface<ID3D11ShaderResourceView>();   // nova referência COM (AddRef)
            width = Width;
            height = Height;
        }

        try
        {
            draw(srv, width, height);
        }
        finally
        {
            srv.Dispose();   // a textura só morre quando a última referência sair
        }

        return true;
    }

    private void OnFrameArrived(Direct3D11CaptureFramePool sender, object args)
    {
        if (_disposed)
            return;

        try
        {
            using var frame = sender.TryGetNextFrame();
            if (frame is null)
            {
                return;
            }

            SizeInt32 content = frame.ContentSize;
            if (content.Width <= 0 || content.Height <= 0)
                return;
            using ID3D11Texture2D frameTexture = GetTexture(frame.Surface);
            lock (_textureLock)
            {
                if (_disposed)
                    return;
                EnsureTexture(content.Width, content.Height);

                var box = new Vortice.Mathematics.Box(0, 0, 0, content.Width, content.Height, 1);
                _gfx.Context.CopySubresourceRegion(_texture!, 0, 0, 0, 0, frameTexture, 0, box);
            }

            // Se o conteúdo mudou de tamanho, recria o pool para o novo tamanho.
            if (content.Width != _poolSize.Width || content.Height != _poolSize.Height)
            {
                _poolSize = content;
                sender.Recreate(_gfx.WinRtDevice, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, content);
            }
            Fps.Tick();
            _onFrame?.Invoke();
        }
        catch (Exception ex)
        {
            DebugTrace.Log($"OnFrameArrived: {ex}");
            ErrorMessage = ex.Message;
            State = SourceState.Error;
        }
    }

    private void EnsureTexture(int width, int height)
    {
        if (_texture is not null && Width == width && Height == height)
            return;

        _srv?.Dispose();
        _texture?.Dispose();

        var desc = new Texture2DDescription
        {
            Width = (uint)width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.B8G8R8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };

        _texture = _gfx.Device.CreateTexture2D(desc);
        _srv = _gfx.Device.CreateShaderResourceView(_texture);
        Width = width;
        Height = height;
    }

    private static ID3D11Texture2D GetTexture(Windows.Graphics.DirectX.Direct3D11.IDirect3DSurface surface)
    {
        var access = surface.As<Parelha.Interop.IDirect3DDxgiInterfaceAccess>();
        Guid iid = Iids.ID3D11Texture2D;
        Marshal.ThrowExceptionForHR(access.GetInterface(ref iid, out IntPtr texturePtr));
        return new ID3D11Texture2D(texturePtr);
    }

    private static GraphicsCaptureItem CreateItemForWindow(IntPtr hwnd)
    {
        const string className = "Windows.Graphics.Capture.GraphicsCaptureItem";
        Marshal.ThrowExceptionForHR(NativeMethods.WindowsCreateString(className, className.Length, out IntPtr hstring));
        try
        {
            Guid interopIid = Iids.IGraphicsCaptureItemInterop;
            Marshal.ThrowExceptionForHR(NativeMethods.RoGetActivationFactory(hstring, ref interopIid, out IntPtr factoryPtr));
            try
            {
                var interop = (IGraphicsCaptureItemInterop)Marshal.GetObjectForIUnknown(factoryPtr);
                Guid itemIid = Iids.IGraphicsCaptureItem;
                Marshal.ThrowExceptionForHR(interop.CreateForWindow(hwnd, ref itemIid, out IntPtr itemPtr));
                try
                {
                    return MarshalInspectable<GraphicsCaptureItem>.FromAbi(itemPtr);
                }
                finally
                {
                    Marshal.Release(itemPtr);
                }
            }
            finally
            {
                Marshal.Release(factoryPtr);
            }
        }
        finally
        {
            NativeMethods.WindowsDeleteString(hstring);
        }
    }

    private void OnItemClosed(GraphicsCaptureItem sender, object args)
    {
        State = SourceState.Closed;
    }

    private void Cleanup()
    {
        if (_item is not null)
            _item.Closed -= OnItemClosed;

        if (_pool is not null)
            _pool.FrameArrived -= OnFrameArrived;

        DebugTrace.Log("Cleanup: session.Dispose...");
        _session?.Dispose();
        DebugTrace.Log("Cleanup: pool.Dispose...");
        _pool?.Dispose();
        DebugTrace.Log("Cleanup: ok");
        _session = null;
        _pool = null;
        _item = null;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        // Os objetos WinRT nasceram numa thread MTA (ver Start); precisam morrer lá também.
        // Falha ao encerrar nunca pode derrubar o app.
        try
        {
            Task.Run(Cleanup).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            DebugTrace.Log($"Dispose/Cleanup: {ex}");
        }

        DebugTrace.Log("Dispose: aguardando _textureLock");
        lock (_textureLock)
        {
            DebugTrace.Log("Dispose: dentro do lock");
            _srv?.Dispose();
            _texture?.Dispose();
            _srv = null;
            _texture = null;
        }

        State = SourceState.Idle;
    }
}
