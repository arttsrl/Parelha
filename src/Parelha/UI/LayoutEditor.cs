using Parelha.Layout;

namespace Parelha.UI;

public enum EditCursor
{
    Default,
    ResizeHorizontal,
    ResizeVertical
}

/// <summary>
/// Edição das divisórias com o mouse. Trabalha em pixels do HWND de prévia (as divisórias são
/// desenhadas pelo renderer D3D; aqui só se faz o hit-test e o arrasto).
/// </summary>
public sealed class LayoutEditor
{
    private const double HitTolerancePx = 7;

    private readonly CompositionState _state;
    private readonly Action _requestRender;
    private int _dragIndex = -1;
    private DividerOrientation _dragOrientation;

    public LayoutEditor(CompositionState state, Action requestRender)
    {
        _state = state;
        _requestRender = requestRender;
    }

    public bool IsDragging => _dragIndex >= 0;

    /// <summary>Divisória sob o ponto (x, y), em pixels de uma área width×height; null se nenhuma.</summary>
    public Divider? HitTest(int x, int y, int width, int height)
    {
        if (!_state.ShowDividers || width <= 0 || height <= 0)
            return null;

        double nx = (double)x / width;
        double ny = (double)y / height;

        foreach (var d in _state.Layout.Dividers)
        {
            if (d.Orientation == DividerOrientation.Vertical)
            {
                if (Math.Abs(nx * width - d.Position * width) <= HitTolerancePx && ny >= d.From && ny <= d.To)
                    return d;
            }
            else if (Math.Abs(ny * height - d.Position * height) <= HitTolerancePx && nx >= d.From && nx <= d.To)
            {
                return d;
            }
        }

        return null;
    }

    public EditCursor CursorAt(int x, int y, int width, int height)
    {
        var d = IsDragging ? FindDragged() : HitTest(x, y, width, height);
        return d switch
        {
            { Orientation: DividerOrientation.Vertical } => EditCursor.ResizeHorizontal,
            { Orientation: DividerOrientation.Horizontal } => EditCursor.ResizeVertical,
            _ => EditCursor.Default
        };
    }

    /// <summary>Retorna true se começou um arrasto (o chamador deve capturar o mouse).</summary>
    public bool MouseDown(int x, int y, int width, int height)
    {
        if (HitTest(x, y, width, height) is not { } d)
            return false;

        _dragIndex = d.SplitIndex;
        _dragOrientation = d.Orientation;
        return true;
    }

    public void MouseMove(int x, int y, int width, int height)
    {
        if (!IsDragging || width <= 0 || height <= 0)
            return;

        double value = _dragOrientation == DividerOrientation.Vertical
            ? (double)x / width
            : (double)y / height;

        _state.SetSplit(_dragIndex, value);
        _requestRender();
    }

    public void MouseUp() => _dragIndex = -1;

    private Divider? FindDragged() =>
        _state.Layout.Dividers.Where(d => d.SplitIndex == _dragIndex).Select(d => (Divider?)d).FirstOrDefault();
}
