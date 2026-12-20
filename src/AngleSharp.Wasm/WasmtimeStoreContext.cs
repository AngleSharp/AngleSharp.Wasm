namespace AngleSharp.Wasm;

using System;
using Wasmtime;

/// <summary>
/// Owns a Wasmtime store and refills its fuel and time when the host calls into it.
/// </summary>
internal sealed class WasmtimeStoreContext
{
    private readonly ulong? _fuel;
    private readonly EpochTicker? _ticker;
    private int _depth;

    internal WasmtimeStoreContext(Store store, ulong? fuel, EpochTicker? ticker = null)
    {
        Store = store;
        _fuel = fuel;
        _ticker = ticker;
    }

    internal Store Store { get; }

    /// <summary>
    /// Runs WebAssembly code in this store. Only the outermost entry refills the fuel and sets
    /// the deadline, so a host import that calls back into the store cannot reset the budget of
    /// the call it runs in. A deadline that is over is a <see cref="TimeoutException"/>.
    /// The state is passed through so callers can use a static lambda and allocate nothing per call.
    /// </summary>
    internal T Run<TState, T>(Func<TState, T> action, TState state)
    {
        var outermost = _depth++ == 0;

        try
        {
            if (outermost)
            {
                if (_fuel is ulong fuel)
                {
                    Store.Fuel = fuel;
                }

                if (_ticker is not null)
                {
                    Store.SetEpochDeadline(_ticker.Ticks);
                }
            }

            return action(state);
        }
        catch (TrapException exception) when (exception.Type == TrapCode.Interrupt && _ticker is not null)
        {
            throw new TimeoutException($"The WebAssembly code ran longer than the time limit of {_ticker.Timeout}.", exception);
        }
        finally
        {
            _depth--;
        }
    }
}
