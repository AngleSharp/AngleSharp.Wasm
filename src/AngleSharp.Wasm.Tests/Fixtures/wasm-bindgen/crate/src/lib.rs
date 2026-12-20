//! The wasm-bindgen fixture: strings through the linear memory (TextEncoder/TextDecoder in
//! the glue), JS values held by Rust (the externref table the glue grows and fills), a
//! struct exported as a class, a callback into a script, and a DOM write via web-sys.
use wasm_bindgen::prelude::*;

#[wasm_bindgen(start)]
pub fn start() -> Result<(), JsValue> {
    let document = web_sys::window().unwrap().document().unwrap();
    let output = document.get_element_by_id("output").unwrap();
    output.set_text_content(Some("Hello from Rust"));
    Ok(())
}

#[wasm_bindgen]
pub fn greet(name: &str) -> String {
    format!("Hello, {}!", name)
}

#[wasm_bindgen]
pub fn sum(values: &[i32]) -> i64 {
    values.iter().map(|&v| v as i64).sum()
}

#[wasm_bindgen]
pub fn call_twice(callback: &js_sys::Function, value: JsValue) -> Result<JsValue, JsValue> {
    let first = callback.call1(&JsValue::NULL, &value)?;
    callback.call1(&JsValue::NULL, &first)
}

#[wasm_bindgen]
pub struct Counter {
    count: u32,
    label: String,
}

#[wasm_bindgen]
impl Counter {
    #[wasm_bindgen(constructor)]
    pub fn new(label: String) -> Counter {
        Counter { count: 0, label }
    }

    pub fn increment(&mut self) -> u32 {
        self.count += 1;
        self.count
    }

    pub fn describe(&self) -> String {
        format!("{}: {}", self.label, self.count)
    }
}
