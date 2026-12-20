#!/usr/bin/env sh
# Rebuilds the wasm-bindgen fixture (--target web, an ES module loading fixture_bg.wasm).
# Needs Rust with the wasm32-unknown-unknown target and wasm-bindgen-cli 0.2.130
# (cargo install wasm-bindgen-cli --version 0.2.130).
set -e
cd "$(dirname "$0")"
target="${CARGO_TARGET_DIR:-${TMPDIR:-/tmp}/anglesharp-wasm-fixture-target}"
cargo build --manifest-path crate/Cargo.toml --release --target wasm32-unknown-unknown --target-dir "$target"
wasm-bindgen --target web --no-typescript --out-dir . "$target/wasm32-unknown-unknown/release/fixture.wasm"
