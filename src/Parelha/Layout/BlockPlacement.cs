namespace Parelha.Layout;

/// <summary>Onde desenhar (viewport, em pixels) e qual parte da fonte amostrar (uv, 0–1).</summary>
public readonly record struct Placement(
    float ViewX, float ViewY, float ViewW, float ViewH,
    float UvX, float UvY, float UvW, float UvH);

public static class BlockPlacement
{
    /// <summary>
    /// Calcula o encaixe de uma fonte (srcW×srcH) num bloco (em pixels), aplicando o recorte e o
    /// modo Ajustar/Preencher. Nunca distorce: a proporção da região recortada é sempre mantida.
    /// Retorna null se algo estiver com tamanho inválido.
    /// </summary>
    public static Placement? Compute(double bx, double by, double bw, double bh, int srcW, int srcH, SourceSettings s)
    {
        var c = s.Crop;
        double regionW = c.W * srcW;
        double regionH = c.H * srcH;
        if (bw < 1 || bh < 1 || regionW < 1 || regionH < 1)
            return null;

        if (s.Fit == FitMode.Stretch)
        {
            // Escolha explícita do usuário: ocupa o bloco inteiro mesmo mudando a proporção.
            return new Placement((float)bx, (float)by, (float)bw, (float)bh,
                (float)c.X, (float)c.Y, (float)c.W, (float)c.H);
        }

        if (s.Fit == FitMode.Fit)
        {
            double scale = Math.Min(bw / regionW, bh / regionH);
            double vw = regionW * scale;
            double vh = regionH * scale;
            return new Placement(
                (float)(bx + (bw - vw) / 2), (float)(by + (bh - vh) / 2), (float)vw, (float)vh,
                (float)c.X, (float)c.Y, (float)c.W, (float)c.H);
        }

        // Preencher: bloco inteiro; corta (centralizado) o que passar da proporção do bloco.
        double regionAspect = regionW / regionH;
        double blockAspect = bw / bh;
        double uvX = c.X, uvY = c.Y, uvW = c.W, uvH = c.H;

        if (regionAspect > blockAspect)
        {
            uvW = c.W * blockAspect / regionAspect;
            uvX = c.X + (c.W - uvW) / 2;
        }
        else
        {
            uvH = c.H * regionAspect / blockAspect;
            uvY = c.Y + (c.H - uvH) / 2;
        }

        return new Placement((float)bx, (float)by, (float)bw, (float)bh,
            (float)uvX, (float)uvY, (float)uvW, (float)uvH);
    }
}
