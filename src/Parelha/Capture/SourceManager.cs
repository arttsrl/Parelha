using Parelha.Rendering;

namespace Parelha.Capture;

public enum AddResult
{
    Added,
    LimitReached,
    AlreadyAdded
}

/// <summary>Conjunto de fontes ativas (máx. 4). Thread-safe; o renderer lê por Snapshot().</summary>
public sealed class SourceManager : IDisposable
{
    public const int MaxSources = 4;

    private readonly GraphicsDevice _gfx;
    private readonly List<CaptureSource> _sources = new();
    private readonly object _lock = new();

    /// <summary>Disparado (em thread de captura) quando qualquer fonte recebe quadro novo.</summary>
    public event Action? FrameArrived;

    public SourceManager(GraphicsDevice gfx) => _gfx = gfx;

    public IReadOnlyList<CaptureSource> Snapshot()
    {
        lock (_lock)
            return _sources.ToArray();
    }

    public AddResult Add(WindowInfo window, out CaptureSource? source)
    {
        lock (_lock)
        {
            source = null;
            if (_sources.Count >= MaxSources)
                return AddResult.LimitReached;
            if (_sources.Any(s => s.Window.Handle == window.Handle))
                return AddResult.AlreadyAdded;

            source = new CaptureSource(_gfx, window, () => FrameArrived?.Invoke());
            _sources.Add(source);
        }

        source.Start();
        return AddResult.Added;
    }

    public void Remove(CaptureSource source)
    {
        lock (_lock)
        {
            if (!_sources.Remove(source))
                return;
        }

        source.Dispose();
    }

    /// <summary>Troca a janela de uma fonte mantendo a posição dela na lista.</summary>
    public AddResult Replace(CaptureSource old, WindowInfo window, out CaptureSource? replacement)
    {
        lock (_lock)
        {
            replacement = null;
            int index = _sources.IndexOf(old);
            if (index < 0)
                return AddResult.LimitReached;
            if (_sources.Any(s => s != old && s.Window.Handle == window.Handle))
                return AddResult.AlreadyAdded;

            replacement = new CaptureSource(_gfx, window, () => FrameArrived?.Invoke());
            _sources[index] = replacement;
        }

        old.Dispose();
        replacement.Start();
        return AddResult.Added;
    }

    /// <summary>Move a fonte para cima (-1) ou para baixo (+1): define em qual bloco do layout ela aparece.</summary>
    public bool Move(CaptureSource source, int delta)
    {
        lock (_lock)
        {
            int index = _sources.IndexOf(source);
            int target = index + delta;
            if (index < 0 || target < 0 || target >= _sources.Count)
                return false;

            _sources.RemoveAt(index);
            _sources.Insert(target, source);
            return true;
        }
    }

    public void Dispose()
    {
        CaptureSource[] all;
        lock (_lock)
        {
            all = _sources.ToArray();
            _sources.Clear();
        }

        foreach (var source in all)
            source.Dispose();
    }
}
