namespace AngleSharp.Wasm;

using System;
using System.Threading;
using Wasmtime;

/// <summary>
/// Advances the epoch of an engine in fixed steps, so the deadlines of its stores (a number of
/// steps) measure the time of calls. The timer reaches the engine only weakly: a runtime that
/// is gone without being disposed takes its engine along, and the timer stops then.
/// </summary>
internal sealed class EpochTicker : IDisposable
{
    /// <summary>
    /// The length of a step.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(10);

    private readonly Timer _timer;

    public EpochTicker(Engine engine, TimeSpan timeout)
    {
        Timeout = timeout;
        // a step more, as the first one may come right away
        Ticks = (ulong)Math.Ceiling(timeout.Ticks / (double)Interval.Ticks) + 1;
        var state = new State(new WeakReference<Engine>(engine));
        _timer = new Timer(Tick, state, Interval, Interval);
        state.Timer = _timer;
    }

    /// <summary>
    /// Gets the time a call may run.
    /// </summary>
    public TimeSpan Timeout { get; }

    /// <summary>
    /// Gets the number of steps a call may run.
    /// </summary>
    public ulong Ticks { get; }

    public void Dispose() => _timer.Dispose();

    private static void Tick(object? value)
    {
        var state = (State)value!;

        try
        {
            if (state.Engine.TryGetTarget(out var engine))
            {
                engine.IncrementEpoch();
                return;
            }
        }
        catch (ObjectDisposedException)
        {
        }

        state.Timer?.Dispose();
    }

    private sealed class State
    {
        public State(WeakReference<Engine> engine)
        {
            Engine = engine;
        }

        public WeakReference<Engine> Engine { get; }

        public Timer? Timer { get; set; }
    }
}
