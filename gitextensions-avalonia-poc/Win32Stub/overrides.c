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
