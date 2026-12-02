using System.Diagnostics;
using Parelha.Capture;
using Parelha.Diagnostics;
using Parelha.Interop;
using Parelha.Layout;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;

namespace Parelha.Rendering;

/// <summary>
/// Desenha as fontes na swap chain de um HWND, uma por bloco do layout atual. Cada bloco aplica
/// o recorte (retângulo UV no shader) e o modo Ajustar/Preencher — sem esticar. Também desenha
/// as divisórias arrastáveis (airspace: controles WPF não aparecem sobre o HwndHost).
/// Roda numa thread própria e só renderiza quando chega quadro novo (ou por timeout).
/// </summary>
public sealed class PreviewRenderer : IDisposable
{
    private const string Hlsl = @"
Texture2D tex : register(t0);
SamplerState smp : register(s0);
cbuffer Region : register(b0) { float4 uvRect; };   // x, y, w, h (0–1) da região da fonte a mostrar

struct VSOut { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

VSOut VS(uint id : SV_VertexID)
{
    // Triângulo que cobre a viewport inteira; a viewport define a área desenhada.
    float2 uv = float2((id << 1) & 2, id & 2);
    VSOut o;
    o.pos = float4(uv * float2(2, -2) + float2(-1, 1), 0, 1);
    o.uv = uv;
    return o;
}

float4 PS(VSOut i) : SV_Target
{
    return float4(tex.Sample(smp, uvRect.xy + i.uv * uvRect.zw).rgb, 1);
}

float4 PSSolid(VSOut i) : SV_Target
{
    return float4(0.85, 0.85, 0.85, 1);   // cor das divisórias
}";

    private const float DividerThickness = 4f;

    private const double MinRenderInterval = 1.0 / 120.0;

    private readonly GraphicsDevice _gfx;
    private readonly SourceManager _sources;
    private readonly CompositionState _composition;
    private readonly IntPtr _hwnd;
    private readonly AutoResetEvent _frameSignal = new(false);
    private readonly Thread _thread;
    private readonly CancellationTokenSource _cts = new();

    public FpsCounter RenderFps { get; } = new();
    public string? ErrorMessage { get; private set; }

    /// <summary>Pausa o desenho (ex.: janela principal por baixo da tela cheia).</summary>
    public volatile bool Paused;

    public PreviewRenderer(GraphicsDevice gfx, SourceManager sources, CompositionState composition, IntPtr hwnd)
    {
        _gfx = gfx;
        _sources = sources;
        _composition = composition;
        _hwnd = hwnd;
        _sources.FrameArrived += RequestRender;
        _thread = new Thread(RenderLoop) { IsBackground = true, Name = "Parelha.Render" };
        _thread.Start();
    }

    /// <summary>Chamado pela captura quando chega quadro novo.</summary>
    public void RequestRender() => _frameSignal.Set();

    private void RenderLoop()
    {
        IDXGISwapChain1? swapChain = null;
        ID3D11RenderTargetView? rtv = null;
        ID3D11VertexShader? vs = null;
        ID3D11PixelShader? ps = null;
        ID3D11PixelShader? psSolid = null;
        ID3D11Buffer? regionBuffer = null;
        ID3D11SamplerState? sampler = null;
        int width = 0, height = 0;
        long lastRender = 0;

        NativeMethods.timeBeginPeriod(1);
        try
        {
            vs = _gfx.Device.CreateVertexShader(ShaderCompiler.Compile(Hlsl, "VS", "vs_4_0"));
            ps = _gfx.Device.CreatePixelShader(ShaderCompiler.Compile(Hlsl, "PS", "ps_4_0"));
            psSolid = _gfx.Device.CreatePixelShader(ShaderCompiler.Compile(Hlsl, "PSSolid", "ps_4_0"));
            sampler = _gfx.Device.CreateSamplerState(SamplerDescription.LinearClamp);
            regionBuffer = _gfx.Device.CreateBuffer(new BufferDescription(16, BindFlags.ConstantBuffer));

            var ctx = _gfx.Context;

            while (!_cts.IsCancellationRequested)
            {
                _frameSignal.WaitOne(100);

                // Teto de ~120 renders/s: fontes de 30–60 FPS não precisam de mais, e vários
                // quadros chegando juntos (4 fontes) viram um único render.
                double sinceLast = (Stopwatch.GetTimestamp() - lastRender) / (double)Stopwatch.Frequency;
                if (sinceLast < MinRenderInterval)
                    Thread.Sleep(TimeSpan.FromSeconds(MinRenderInterval - sinceLast));
                lastRender = Stopwatch.GetTimestamp();
                if (_cts.IsCancellationRequested)
                    break;
                if (Paused)
                    continue;

                if (!NativeMethods.GetClientRect(_hwnd, out var rect))
                    continue;

                int w = rect.Right - rect.Left;
                int h = rect.Bottom - rect.Top;
                if (w <= 0 || h <= 0)
                    continue;

                if (swapChain is null)
                {
                    var desc = new SwapChainDescription1
                    {
                        Width = (uint)w,
                        Height = (uint)h,
                        Format = Format.B8G8R8A8_UNorm,
                        Stereo = false,
                        SampleDescription = new SampleDescription(1, 0),
                        BufferUsage = Usage.RenderTargetOutput,
                        BufferCount = 2,
                        Scaling = Scaling.Stretch,
                        SwapEffect = SwapEffect.FlipDiscard,
                        AlphaMode = AlphaMode.Ignore,
                        Flags = SwapChainFlags.None
                    };
                    swapChain = _gfx.Factory.CreateSwapChainForHwnd(_gfx.Device, _hwnd, desc);
                    width = w;
                    height = h;
                    rtv = CreateRtv(swapChain);
                }
                else if (w != width || h != height)
                {
                    rtv?.Dispose();
                    rtv = null;
                    swapChain.ResizeBuffers(0, (uint)w, (uint)h, Format.Unknown, SwapChainFlags.None);
                    width = w;
                    height = h;
                    rtv = CreateRtv(swapChain);
                }

                lock (_gfx.RenderLock)
                {
                ctx.OMSetRenderTargets(rtv!);
                ctx.RSSetViewport(0, 0, width, height);
                ctx.ClearRenderTargetView(rtv!, new Color4(0f, 0f, 0f, 1f));

                ctx.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
                ctx.VSSetShader(vs);
                ctx.PSSetShader(ps);
                ctx.PSSetSampler(0, sampler);
                ctx.PSSetConstantBuffer(0, regionBuffer);

                var layout = _composition.Layout;
                var blocks = layout.Blocks;
                var sources = _sources.Snapshot();
                for (int i = 0; i < sources.Count && i < blocks.Length; i++)
                {
                    var block = blocks[i];
                    var source = sources[i];
                    var settings = source.Settings;

                    source.WithTexture((srv, srcW, srcH) =>
                    {
                        var placement = BlockPlacement.Compute(
                            block.X * width, block.Y * height, block.W * width, block.H * height,
                            srcW, srcH, settings);
                        if (placement is not { } p)
                            return;

                        var uv = new System.Numerics.Vector4(p.UvX, p.UvY, p.UvW, p.UvH);
                        ctx.UpdateSubresource(in uv, regionBuffer);
                        ctx.RSSetViewport(p.ViewX, p.ViewY, p.ViewW, p.ViewH);
                        ctx.PSSetShaderResource(0, srv);
                        ctx.Draw(3, 0);
                        ctx.PSSetShaderResource(0, null!);
                    });
                }

                if (_composition.ShowDividers)
                {
                    ctx.PSSetShader(psSolid);
                    foreach (var d in layout.Dividers)
                    {
                        float x, y, dw, dh;
                        if (d.Orientation == DividerOrientation.Vertical)
                        {
                            x = (float)(d.Position * width) - DividerThickness / 2;
                            y = (float)(d.From * height);
                            dw = DividerThickness;
                            dh = (float)((d.To - d.From) * height);
                        }
                        else
                        {
                            x = (float)(d.From * width);
                            y = (float)(d.Position * height) - DividerThickness / 2;
                            dw = (float)((d.To - d.From) * width);
                            dh = DividerThickness;
                        }

                        ctx.RSSetViewport(x, y, dw, dh);
                        ctx.Draw(3, 0);
                    }
                }

                swapChain.Present(1, PresentFlags.None);
                }
                RenderFps.Tick();
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            NativeMethods.timeEndPeriod(1);
            _gfx.Context.ClearState();
            rtv?.Dispose();
            sampler?.Dispose();
            regionBuffer?.Dispose();
            psSolid?.Dispose();
            ps?.Dispose();
            vs?.Dispose();
            swapChain?.Dispose();
        }
    }

    private ID3D11RenderTargetView CreateRtv(IDXGISwapChain1 swapChain)
    {
        using var backBuffer = swapChain.GetBuffer<ID3D11Texture2D>(0);
        return _gfx.Device.CreateRenderTargetView(backBuffer);
    }

    public void Dispose()
    {
        _sources.FrameArrived -= RequestRender;
        _cts.Cancel();
        _frameSignal.Set();
        _thread.Join(2000);
        _frameSignal.Dispose();
        _cts.Dispose();
    }
}
