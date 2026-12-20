// The Emscripten fixture: main() printing to stdout (console.log via the glue), functions
// called by ccall/cwrap with strings through the linear memory, memory growth (the glue then
// updates its HEAP views from memory.buffer), and EM_JS reaching the DOM.
#include <emscripten.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <ctype.h>

EM_JS(void, set_output, (const char* text), {
  document.getElementById('output').textContent = UTF8ToString(text);
});

EMSCRIPTEN_KEEPALIVE int add(int a, int b) {
  return a + b;
}

EMSCRIPTEN_KEEPALIVE const char* shout(const char* text) {
  static char buffer[256];
  size_t i = 0;

  for (; text[i] && i < sizeof(buffer) - 2; i++) {
    buffer[i] = (char)toupper((unsigned char)text[i]);
  }

  buffer[i] = '!';
  buffer[i + 1] = 0;
  return buffer;
}

// allocates (and touches) the given number of MiB, which grows the memory, and gives a checksum
EMSCRIPTEN_KEEPALIVE int grow_and_sum(int mebibytes) {
  size_t size = (size_t)mebibytes * 1024 * 1024;
  unsigned char* data = malloc(size);
  int sum = 0;

  if (!data) {
    return -1;
  }

  for (size_t i = 0; i < size; i += 4096) {
    data[i] = (unsigned char)(i / 4096);
  }

  for (size_t i = 0; i < size; i += 4096) {
    sum += data[i];
  }

  free(data);
  return sum;
}

int main(void) {
  printf("Hello from Emscripten\n");
  set_output("Hello from C");
  return 0;
}
