# 1.3.0

Released on Sunday, December 21 2026.

- Fixed a document whose scripts instantiated a module importing their functions never being released, with its store and memories
- Fixed the objects of WebAssembly being shared by the documents of a browsing context, instead of each document having its own
- Fixed the same function of WebAssembly not being the same for scripts when the Wasmtime package changed its internals; this is now an error
- Fixed `WebAssembly.Module.imports()` and `WebAssembly.Module.exports()` giving empty descriptor objects with `WasmDom.Register`
- Updated `memory.buffer` to throw instead of giving a copy when the bytes of the memory can't be shared
- Updated `WasmRuntimeOptions` with a `Timeout` per call, 30 seconds by default (`null` turns it off)
- Added `WebAssembly` to the members exposed to workers
- Added end-to-end tests running the output of Emscripten, wasm-bindgen and TinyGo with AngleSharp.Js

# 1.2.0

Released on Tuesday, November 24 2026.

- Updated `WebAssembly` to no longer appear as members or global members
- Updated minimum version of AngleSharp to 1.11.0
- Added the WebAssembly JavaScript API as in browsers for scripts
- Added `memory.buffer` sharing the bytes of the memory with scripts
- Added import objects of scripts
- Added `WasmDom.Register`, the DOM of this library declared for a scripting engine

# 1.1.1

Released on Thursday, November 12 2026.

- Fixed host import arguments arriving as `double` instead of their WebAssembly types (#18) @michaelthyregod
- Added trimming and Native AOT compatibility (`IsAotCompatible`) for the .NET 8 and .NET 10 targets (#17) @michaelthyregod
- Added `WasmRuntimeOptions` to limit memory size, table elements and fuel per call (#19) @michaelthyregod

# 1.1.0

Released on Friday, August 21 2026.

- Updated with compile options support (#13)
- Added `WebAssembly.CompileError`, `WebAssembly.LinkError`, and `WebAssembly.RuntimeError` projections (#14)
- Added `WebAssembly.compileStreaming` and `WebAssembly.instantiateStreaming` methods (#12)
- Added `WebAssembly.validate` method (#11)
- Added `WebAssembly.Exception` object projection (#10)
- Added `WebAssembly.Tag` object projection (#9)
- Added `WebAssembly.Global` object projection (#8)
- Added `WebAssembly.Table` object projection (#7)
- Added `WebAssembly.Memory` object projection (#6)

# 1.0.0

Released on Friday, July 31 2026.

- Added `wasmtime` as Wasm engine
- Added integration with exposure as DOM objects

# 0.13.0

Released on Sunday, June 6 2021.

- Initial release (placeholder)
