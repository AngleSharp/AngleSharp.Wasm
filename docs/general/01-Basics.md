---
title: "Getting Started"
section: "AngleSharp.Wasm"
---
# Getting Started

## Requirements

AngleSharp.Wasm currently targets modern .NET runtimes and is available for .NET 8 and .NET 10.

You need to have AngleSharp installed already. This could be done via NuGet:

```ps1
Install-Package AngleSharp
```

If you want JavaScript-side access to `window.WebAssembly`, you also need a scripting setup (for example, AngleSharp.Js) that discovers exported DOM members from loaded assemblies, or is given the registration of this library (see below).

## Getting AngleSharp.Wasm over NuGet

The simplest way of integrating AngleSharp.Wasm to your project is by using NuGet. You can install AngleSharp.Wasm by opening the package manager console (PM) and typing in the following statement:

```ps1
Install-Package AngleSharp.Wasm
```

You can also use the graphical library package manager ("Manage NuGet Packages for Solution"). Searching for "AngleSharp.Wasm" in the official NuGet online feed will find this library.

## Setting up AngleSharp.Wasm

To use AngleSharp.Wasm you need to add it to your `Configuration` coming from AngleSharp itself.

If you just want a configuration *that works* you should use the following code:

```cs
var config = Configuration.Default
    .WithWasm(); // from AngleSharp.Wasm
```

This will register everything related for running WebAssembly.

## Optional: Register Host Imports

If your Wasm module imports host functions, register import providers:

```cs
var config = Configuration.Default
        .WithWasm()
        .WithWasmImports(context =>
        {
                return new[]
                {
                        new WasmImportFunction(
                                moduleName: "host",
                                functionName: "answer",
                                parameterTypes: Array.Empty<WasmValueType>(),
                                resultTypes: new[] { WasmValueType.Int32 },
                                callback: _ => 41),
                };
        });
```

## Scripting Without Reflection

AngleSharp.Js finds the DOM of this library by reflecting over its DOM attributes by default. A trimmed or natively compiled (AoT) application can instead hand it the registration generated for this library at build time, `AngleSharp.Wasm.WasmDom.Register` (a `DomRegistration` of AngleSharp). It declares the `WebAssembly` namespace with its interfaces (`WebAssembly.Module`, `WebAssembly.Memory`, ...):

```cs
var config = Configuration.Default
    .WithWasm()
    .WithJs(WasmDom.Register);
```

The registration describes the version of the library in use, so it never has to be kept in sync by hand. Several libraries are combined with `DomRegistrations.Combine`.

## What Works Today

- `WithWasm()` registers a default Wasmtime-backed runtime factory, with a timeout of 30 seconds per call.
- `WithWasmImports(...)` can provide host imports for the C# bridge.
- Scripts get the `WebAssembly` namespace of the standard: `validate`, `compile`, `instantiate`, `compileStreaming` and `instantiateStreaming` (giving promises) and the interfaces `Module`, `Instance`, `Memory`, `Table`, `Global`, `Tag`, `Exception` and the errors.
- `memory.buffer` shares the bytes of the memory with scripts.
- The glue code of real toolchains runs: the tests load the output of Emscripten, wasm-bindgen (Rust) and TinyGo in pages with AngleSharp.Js (see `src/AngleSharp.Wasm.Tests/Fixtures`).

## Current Limitations

- Compiling is synchronous: the promises of `compile` and `instantiate` are settled right away, on the thread of the scripts.
- Streaming APIs read the whole response body before compiling. Compile options are forwarded to capable runtimes, but Wasmtime 44 does not support JavaScript string builtins or imported string constants.
- `WebAssembly` is not yet usable in workers, whose contexts (of AngleSharp.Js 1.3.0) don't get the services of their page.
- Shared memories (threads), the exception handling and GC proposals and memories over 2 GiB are not supported.
- Host-created exceptions support tag identity and typed payload inspection. The default Wasmtime 44 backend does not expose native Tag or Exception handles, so runtime-thrown Wasm exceptions are not yet projected.
- The C# bridge (`WebAssembly.Instantiate(window, module)`, `Instance.Invoke(...)`) marshals the numeric value kinds (`i32`, `i64`, `f32`, `f64`); its instances have their own stores and use the imports of `WithWasmImports(...)`, which scripts don't see.
