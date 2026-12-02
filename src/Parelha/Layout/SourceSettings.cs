namespace Parelha.Layout;

public enum FitMode
{
    /// <summary>Imagem inteira, com faixas pretas se a proporção for diferente.</summary>
    Fit,
    /// <summary>Preenche o bloco cortando o excesso (nunca estica).</summary>
    Fill,
    /// <summary>Estica a região para ocupar o bloco inteiro. DISTORCE a imagem; só por escolha explícita do usuário.</summary>
    Stretch
}

/// <summary>Ajustes de uma fonte: modo de encaixe e recorte manual (retângulo normalizado sobre a imagem da fonte).</summary>
public sealed record SourceSettings(FitMode Fit, NormRect Crop)
{
    public static readonly SourceSettings Default = new(FitMode.Fit, NormRect.Full);
}
