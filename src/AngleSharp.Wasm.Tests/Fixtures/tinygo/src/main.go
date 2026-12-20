// The TinyGo fixture: syscall/js in both directions. It writes to the DOM, exports a
// function taking and giving a string (strings cross the boundary through the linear
// memory, read by wasm_exec.js via memory.buffer), and calls back into a script function.
package main

import (
	"strings"
	"syscall/js"
)

func main() {
	document := js.Global().Get("document")
	output := document.Call("getElementById", "output")
	output.Set("textContent", "Hello from TinyGo")

	js.Global().Set("goShout", js.FuncOf(func(this js.Value, args []js.Value) any {
		return strings.ToUpper(args[0].String()) + "!"
	}))

	js.Global().Set("goSum", js.FuncOf(func(this js.Value, args []js.Value) any {
		values := args[0]
		total := 0

		for i := 0; i < values.Length(); i++ {
			total += values.Index(i).Int()
		}

		return total
	}))

	callback := js.Global().Get("onGoReady")

	if callback.Type() == js.TypeFunction {
		callback.Invoke("ready")
	}

	// keep the exported functions alive
	select {}
}
