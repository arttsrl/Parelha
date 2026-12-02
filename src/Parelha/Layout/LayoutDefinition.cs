namespace Parelha.Layout;

public enum DividerOrientation
{
    /// <summary>Linha vertical (separa esquerda/direita); Position é um X.</summary>
    Vertical,
    /// <summary>Linha horizontal (separa cima/baixo); Position é um Y.</summary>
    Horizontal
}

/// <summary>Linha arrastável entre blocos. Position/From/To são normalizados (0–1).</summary>
public readonly record struct Divider(DividerOrientation Orientation, double Position, double From, double To, int SplitIndex);

/// <summary>
/// Layouts do MVP guardados como retângulos normalizados, calculados a partir de poucas
/// "divisões" (splits) ajustáveis. Nada aqui depende de pixels.
/// </summary>
public static class LayoutDefinition
{
    public const double MinBlock = 0.10;   // nenhum bloco menor que 10% da largura/altura

    public static int BlockCount(LayoutKind kind) => kind switch
    {
        LayoutKind.TwoSideBySide or LayoutKind.TwoStacked => 2,
        LayoutKind.ThreeSideBySide or LayoutKind.ThreeStacked or LayoutKind.ThreeFeatured => 3,
        _ => 4
    };

    public static double[] DefaultSplits(LayoutKind kind) => kind switch
    {
        LayoutKind.TwoSideBySide or LayoutKind.TwoStacked => new[] { 0.5 },
        LayoutKind.ThreeSideBySide or LayoutKind.ThreeStacked => new[] { 1.0 / 3, 2.0 / 3 },
        LayoutKind.ThreeFeatured => new[] { 0.66, 0.5 },
        LayoutKind.FourStacked => new[] { 0.25, 0.5, 0.75 },
        _ => new[] { 0.5, 0.5 }
    };

    public static NormRect[] Blocks(LayoutKind kind, double[] s) => kind switch
    {
        LayoutKind.TwoSideBySide => new NormRect[]
        {
            new(0, 0, s[0], 1),
            new(s[0], 0, 1 - s[0], 1)
        },
        LayoutKind.TwoStacked => new NormRect[]
        {
            new(0, 0, 1, s[0]),
            new(0, s[0], 1, 1 - s[0])
        },
        LayoutKind.ThreeSideBySide => new NormRect[]
        {
            new(0, 0, s[0], 1),
            new(s[0], 0, s[1] - s[0], 1),
            new(s[1], 0, 1 - s[1], 1)
        },
        LayoutKind.ThreeStacked => new NormRect[]
        {
            new(0, 0, 1, s[0]),
            new(0, s[0], 1, s[1] - s[0]),
            new(0, s[1], 1, 1 - s[1])
        },
        LayoutKind.ThreeFeatured => new NormRect[]
        {
            new(0, 0, s[0], 1),                       // destaque (esquerda)
            new(s[0], 0, 1 - s[0], s[1]),             // pequena em cima
            new(s[0], s[1], 1 - s[0], 1 - s[1])       // pequena embaixo
        },
        LayoutKind.FourStacked => new NormRect[]
        {
            new(0, 0, 1, s[0]),
            new(0, s[0], 1, s[1] - s[0]),
            new(0, s[1], 1, s[2] - s[1]),
            new(0, s[2], 1, 1 - s[2])
        },
        _ => new NormRect[]
        {
            new(0, 0, s[0], s[1]),
            new(s[0], 0, 1 - s[0], s[1]),
            new(0, s[1], s[0], 1 - s[1]),
            new(s[0], s[1], 1 - s[0], 1 - s[1])
        }
    };

    public static Divider[] Dividers(LayoutKind kind, double[] s) => kind switch
    {
        LayoutKind.TwoSideBySide => new[] { new Divider(DividerOrientation.Vertical, s[0], 0, 1, 0) },
        LayoutKind.TwoStacked => new[] { new Divider(DividerOrientation.Horizontal, s[0], 0, 1, 0) },
        LayoutKind.ThreeSideBySide => new[]
        {
            new Divider(DividerOrientation.Vertical, s[0], 0, 1, 0),
            new Divider(DividerOrientation.Vertical, s[1], 0, 1, 1)
        },
        LayoutKind.ThreeStacked => new[]
        {
            new Divider(DividerOrientation.Horizontal, s[0], 0, 1, 0),
            new Divider(DividerOrientation.Horizontal, s[1], 0, 1, 1)
        },
        LayoutKind.ThreeFeatured => new[]
        {
            new Divider(DividerOrientation.Vertical, s[0], 0, 1, 0),
            new Divider(DividerOrientation.Horizontal, s[1], s[0], 1, 1)
        },
        LayoutKind.FourStacked => new[]
        {
            new Divider(DividerOrientation.Horizontal, s[0], 0, 1, 0),
            new Divider(DividerOrientation.Horizontal, s[1], 0, 1, 1),
            new Divider(DividerOrientation.Horizontal, s[2], 0, 1, 2)
        },
        _ => new[]
        {
            new Divider(DividerOrientation.Vertical, s[0], 0, 1, 0),
            new Divider(DividerOrientation.Horizontal, s[1], 0, 1, 1)
        }
    };

    /// <summary>Layouts cujas divisões são uma sequência ordenada (cada divisão fica entre as vizinhas).</summary>
    private static bool IsSequence(LayoutKind kind) =>
        kind is LayoutKind.ThreeSideBySide or LayoutKind.ThreeStacked or LayoutKind.FourStacked;

    /// <summary>Limita o valor de uma divisão para respeitar o tamanho mínimo dos blocos.</summary>
    public static double Clamp(LayoutKind kind, double[] s, int index, double value)
    {
        double min = MinBlock;
        double max = 1 - MinBlock;

        if (IsSequence(kind))
        {
            if (index > 0) min = s[index - 1] + MinBlock;
            if (index < s.Length - 1) max = s[index + 1] - MinBlock;
        }

        return Math.Clamp(value, min, max);
    }
}
