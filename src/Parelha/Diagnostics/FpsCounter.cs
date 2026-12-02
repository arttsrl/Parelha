using System.Diagnostics;

namespace Parelha.Diagnostics;

/// <summary>Conta eventos por segundo (janela de ~1 s). Seguro para chamar de várias threads.</summary>
public sealed class FpsCounter
{
    private readonly object _lock = new();
    private long _windowStart = Stopwatch.GetTimestamp();
    private int _count;
    private double _fps;
    private long _lastTick;

    public void Tick()
    {
        long now = Stopwatch.GetTimestamp();
        lock (_lock)
        {
            _count++;
            _lastTick = now;
            double elapsed = (now - _windowStart) / (double)Stopwatch.Frequency;
            if (elapsed >= 1.0)
            {
                _fps = _count / elapsed;
                _count = 0;
                _windowStart = now;
            }
        }
    }

    public double Fps
    {
        get
        {
            lock (_lock)
            {
                // Se nada chegou há mais de 2 s, o FPS efetivo é zero.
                return SecondsSinceLastTick() > 2.0 ? 0 : _fps;
            }
        }
    }

    /// <summary>Segundos desde o último evento; +∞ se nunca houve.</summary>
    public double SecondsSinceLast
    {
        get
        {
            lock (_lock) return SecondsSinceLastTick();
        }
    }

    private double SecondsSinceLastTick() =>
        _lastTick == 0 ? double.PositiveInfinity : (Stopwatch.GetTimestamp() - _lastTick) / (double)Stopwatch.Frequency;
}
