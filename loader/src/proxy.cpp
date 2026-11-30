/* dinput8.dll proxy.
 *
 * FFX.exe imports dinput8.dll, and Windows looks in the game folder before the system folder,
 * so the game loads this file. Every export forwards to the real dinput8.dll; names and ordinals
 * match it (see dinput8.def). Booting Fahrenheit is boot.cpp's job: here we only have to be an
 * invisible dinput8.
 */

#include <windows.h>

namespace {
    // Loaded on first use. The first call comes from game code (DirectInput8Create), after the
    // Windows loader is done, so LoadLibrary is safe here while it would not be in DllMain.
    HMODULE real_dinput8() {
        static const HMODULE module = []() -> HMODULE {
            wchar_t path[MAX_PATH];
            const UINT len = GetSystemDirectoryW(path, MAX_PATH); // 32-bit process: Windows redirects this to SysWOW64
            if (len == 0 || len >= MAX_PATH) return nullptr;
            if (wcscat_s(path, L"\\dinput8.dll") != 0) return nullptr;
            return LoadLibraryW(path);
        }();
        return module;
    }

    template <typename Fn>
    Fn real(const char* name) {
        const HMODULE module = real_dinput8();
        return module ? reinterpret_cast<Fn>(GetProcAddress(module, name)) : nullptr;
    }
}

extern "C" {

HRESULT WINAPI proxy_DirectInput8Create(HINSTANCE instance, DWORD version, REFIID riid, LPVOID* out, LPUNKNOWN outer) {
    const auto fn = real<decltype(&proxy_DirectInput8Create)>("DirectInput8Create");
    return fn ? fn(instance, version, riid, out, outer) : E_FAIL;
}

HRESULT WINAPI proxy_DllCanUnloadNow() {
    const auto fn = real<decltype(&proxy_DllCanUnloadNow)>("DllCanUnloadNow");
    return fn ? fn() : S_FALSE;
}

HRESULT WINAPI proxy_DllGetClassObject(REFCLSID clsid, REFIID riid, LPVOID* out) {
    const auto fn = real<decltype(&proxy_DllGetClassObject)>("DllGetClassObject");
    return fn ? fn(clsid, riid, out) : CLASS_E_CLASSNOTAVAILABLE;
}

HRESULT WINAPI proxy_DllRegisterServer() {
    const auto fn = real<decltype(&proxy_DllRegisterServer)>("DllRegisterServer");
    return fn ? fn() : E_FAIL;
}

HRESULT WINAPI proxy_DllUnregisterServer() {
    const auto fn = real<decltype(&proxy_DllUnregisterServer)>("DllUnregisterServer");
    return fn ? fn() : E_FAIL;
}

// The real export returns a pointer to c_dfDIJoystick (a DIDATAFORMAT).
const void* WINAPI proxy_GetdfDIJoystick() {
    const auto fn = real<decltype(&proxy_GetdfDIJoystick)>("GetdfDIJoystick");
    return fn ? fn() : nullptr;
}

}
