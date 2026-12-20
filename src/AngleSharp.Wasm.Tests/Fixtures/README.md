# Toolchain Fixtures

The output of real toolchains, committed so the tests need none of them. `ToolchainTests` serves
these files (through `FixtureRequester`, as a web server would) to pages with AngleSharp.Js, which
load them with the glue code of their toolchain.

| Folder | Toolchain | Output | Rebuild |
| --- | --- | --- | --- |
| `emscripten` | emcc 7.0.5 | `main.js` (classic script, `createModule()`), `main.wasm` | `emscripten/build.sh` |
| `wasm-bindgen` | Rust, wasm-bindgen-cli 0.2.130 | `fixture.js` (ES module, `--target web`), `fixture_bg.wasm` | `wasm-bindgen/build.sh` |
| `tinygo` | TinyGo 0.41.1 (Go 1.26) | `wasm_exec.js`, `main.wasm` | `tinygo/build.sh` |

Each `build.sh` names what it needs. Rebuild a fixture after changing its source (`src/` or
`crate/`) and commit its output.
