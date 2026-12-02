using System.Runtime.InteropServices;
using Parelha.Interop;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;

namespace Parelha.Rendering;

/// <summary>
/// Único ID3D11Device do app (flag BGRA_SUPPORT), compartilhado por captura e renderização.
/// Também expõe o IDirect3DDevice (WinRT) necessário ao Windows.Graphics.Capture.
/// </summary>
public sealed class GraphicsDevice : IDisposable
{
    /// <summary>Um frame completo por vez: dois renderers (janela principal e tela cheia) dividem o mesmo contexto D3D.</summary>
    public object RenderLock { get; } = new();

    public ID3D11Device Device { get; }
    public ID3D11DeviceContext Context { get; }
    public IDXGIFactory2 Factory { get; }
    public IDirect3DDevice WinRtDevice { get; }

    /// <summary>
    /// Cria o dispositivo numa thread MTA do pool. O IDirect3DDevice (WinRT) fica preso ao
    /// apartamento onde nasce; se nascesse na thread da UI (STA), o FrameArrived (MTA) não
    /// conseguiria usá-lo (RPC_E_WRONG_THREAD em Recreate).
    /// </summary>
    public static GraphicsDevice Create() => Task.Run(() => new GraphicsDevice()).GetAwaiter().GetResult();

    private GraphicsDevice()
    {
        var levels = new[] { FeatureLevel.Level_11_1, FeatureLevel.Level_11_0 };
        D3D11.D3D11CreateDevice(
            null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, levels,
            out ID3D11Device device, out _, out ID3D11DeviceContext context).CheckError();

        Device = device;
        Context = context;

        // Captura e render usam o contexto imediato em threads diferentes.
        using (var multithread = Device.QueryInterface<ID3D11Multithread>())
            multithread.SetMultithreadProtected(true);

        using var dxgiDevice = Device.QueryInterface<IDXGIDevice>();
        using var adapter = dxgiDevice.GetAdapter();
        Factory = adapter.GetParent<IDXGIFactory2>();

        int hr = NativeMethods.CreateDirect3D11DeviceFromDXGIDevice(dxgiDevice.NativePointer, out IntPtr inspectable);
        Marshal.ThrowExceptionForHR(hr);
        try
        {
            WinRtDevice = MarshalInterface<IDirect3DDevice>.FromAbi(inspectable);
        }
        finally
        {
            Marshal.Release(inspectable);
        }
    }

    public void Dispose()
    {
        Factory.Dispose();
        Context.Dispose();
        Device.Dispose();
    }
}
