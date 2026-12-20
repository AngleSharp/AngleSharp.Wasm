namespace AngleSharp.Wasm;

using System;

/// <summary>
/// Resource limits for a WebAssembly runtime, honored by the default
/// <see cref="WasmtimeWasmRuntime"/>. Only the <see cref="Timeout"/> is on by default, so code
/// that never ends can't hang the host; set the others when the runtime executes modules from
/// untrusted content.
/// </summary>
public sealed class WasmRuntimeOptions
{
    /// <summary>
    /// Gets or sets the maximum size in bytes that a single linear memory may have. Instantiating
    /// a module whose memory starts larger fails, and growing a memory beyond it fails.
    /// <c>null</c> (the default) means no limit beyond the WebAssembly maximum.
    /// </summary>
    public long? MaximumMemorySize { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of elements that a single table may have. Instantiating a
    /// module whose table starts larger fails, and growing a table beyond it fails.
    /// <c>null</c> (the default) means no limit beyond the WebAssembly maximum.
    /// </summary>
    public uint? MaximumTableElements { get; set; }

    /// <summary>
    /// Gets or sets the fuel that WebAssembly code may consume per call from the host into an
    /// instance, and per instantiation (start function). Fuel is roughly one unit per executed
    /// WebAssembly instruction; when it runs out the call traps. Calls that WebAssembly makes back
    /// into its own instance from a host import share the budget of the outer call.
    /// <c>null</c> (the default) means no limit; setting it enables fuel metering, which slows
    /// down execution.
    /// </summary>
    public ulong? Fuel { get; set; }

    /// <summary>
    /// The default of <see cref="Timeout"/>: 30 seconds.
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets or sets how long WebAssembly code may run per call from the host into an instance,
    /// and per instantiation (start function); when it is over, the call traps (a RuntimeError for
    /// scripts). As with <see cref="Fuel"/>, calls that WebAssembly makes back into its store from
    /// a host import share the time of the outer call, which includes the time of the imports.
    /// The time is measured in steps of a few milliseconds, by Wasmtime's epoch interruption.
    /// <c>null</c> means no limit, which also spares the (small) cost of the checks.
    /// Defaults to <see cref="DefaultTimeout"/>.
    /// </summary>
    public TimeSpan? Timeout { get; set; } = DefaultTimeout;
}
