#!/usr/bin/env sh
# Rebuilds the Emscripten fixture: a classic script defining createModule() (MODULARIZE)
# that fetches main.wasm next to it. Needs emsdk (tested with emcc 7.0.5) on the PATH.
set -e
cd "$(dirname "$0")"
emcc src/main.c -Os -o main.js \
  -sMODULARIZE=1 -sEXPORT_NAME=createModule -sENVIRONMENT=web \
  -sALLOW_MEMORY_GROWTH=1 -sINITIAL_MEMORY=1MB -sSTACK_SIZE=64KB \
  -sEXPORTED_RUNTIME_METHODS=ccall,cwrap,UTF8ToString,HEAPU8 \
  -sEXIT_RUNTIME=0
