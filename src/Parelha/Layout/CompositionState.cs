namespace Parelha.Layout;

/// <summary>Layout atual + divisões. Imutável: a UI troca o objeto inteiro, o renderer só lê.</summary>
public sealed record LayoutSnapshot(LayoutKind Kind, double[] Splits)
{
    public NormRect[] Blocks => LayoutDefinition.Blocks(Kind, Splits);
    public Divider[] Dividers => LayoutDefinition.Dividers(Kind, Splits);
}

/// <summary>
/// Estado compartilhado entre a thread da UI (que edita) e a thread de render (que lê).
/// A troca do snapshot é atômica (referência volátil), então não precisa de lock.
/// </summary>
public sealed class CompositionState
{
    private volatile LayoutSnapshot _layout =
        new(LayoutKind.TwoStacked, LayoutDefinition.DefaultSplits(LayoutKind.TwoStacked));

    public LayoutSnapshot Layout => _layout;

    /// <summary>Mostra as divisórias arrastáveis (modo edição). Some na tela cheia (Fase 4).</summary>
    public volatile bool ShowDividers = true;

    public void SetKind(LayoutKind kind) =>
        _layout = new LayoutSnapshot(kind, LayoutDefinition.DefaultSplits(kind));

    /// <summary>Restaura layout e divisões salvos (já validados).</summary>
    public void Restore(LayoutKind kind, double[] splits) =>
        _layout = new LayoutSnapshot(kind, splits);

    public void SetSplit(int index, double value)
    {
        var current = _layout;
        var splits = (double[])current.Splits.Clone();
        splits[index] = LayoutDefinition.Clamp(current.Kind, splits, index, value);
        _layout = current with { Splits = splits };
    }
}
