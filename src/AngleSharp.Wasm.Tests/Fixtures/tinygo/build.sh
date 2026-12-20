#!/usr/bin/env sh
# Rebuilds the TinyGo fixture: main.wasm and the matching wasm_exec.js of the compiler.
# Needs TinyGo (tested with 0.41.1).
set -e
cd "$(dirname "$0")"
tinygo build -o main.wasm -target wasm -opt z -no-debug -panic trap ./src/main.go
cp "$(tinygo env TINYGOROOT)/targets/wasm_exec.js" wasm_exec.js
