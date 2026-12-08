// Hand-written Win32 stubs whose return value matters (build.sh skips these names when generating no-ops).
#include <stdlib.h>

// GetDeviceCaps(hdc, index): report 96 DPI (or GE_DPI) for LOGPIXELSX/LOGPIXELSY so DpiUtil scales by 1.0, not 0.
int GetDeviceCaps(void* hdc, int index)
{
    (void)hdc;
    if (index == 88 || index == 90) { const char* d = getenv("GE_DPI"); return d ? atoi(d) : 96; }
    if (index == 12) return 32;   // BITSPIXEL
    if (index == 14) return 1;    // PLANES
    return 0;
}

// SendMessage: forwarded to a managed handler registered by the compatibility layer (ge_set_sendmessage), which
// dispatches the message to the control owning the (fake) window handle, e.g. RichEdit EM_SETCHARFORMAT.
#include <stdint.h>
typedef intptr_t (*ge_sendmessage_fn)(intptr_t hwnd, uint32_t msg, intptr_t wparam, intptr_t lparam);
static ge_sendmessage_fn g_sendmessage;
void ge_set_sendmessage(ge_sendmessage_fn fn) { g_sendmessage = fn; }
intptr_t SendMessage(intptr_t hwnd, uint32_t msg, intptr_t wparam, intptr_t lparam) { return g_sendmessage ? g_sendmessage(hwnd, msg, wparam, lparam) : 0; }
intptr_t SendMessageW(intptr_t hwnd, uint32_t msg, intptr_t wparam, intptr_t lparam) { return SendMessage(hwnd, msg, wparam, lparam); }
intptr_t SendMessageA(intptr_t hwnd, uint32_t msg, intptr_t wparam, intptr_t lparam) { return SendMessage(hwnd, msg, wparam, lparam); }
