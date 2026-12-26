#include <windows.h>
extern "C" __declspec(dllexport) void* GetPluginFactory() {
#ifdef FIXTURE_Hang
    Sleep(INFINITE);
#else
    TerminateProcess(GetCurrentProcess(), 42);
#endif
    return nullptr;
}
