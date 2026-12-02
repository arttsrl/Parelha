namespace Parelha.Layout;

/// <summary>Retângulo normalizado (0–1): funciona em qualquer resolução/proporção.</summary>
public readonly record struct NormRect(double X, double Y, double W, double H)
{
    public static readonly NormRect Full = new(0, 0, 1, 1);
}
