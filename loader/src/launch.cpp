/* Starts FFX Doom Mode when the game is launched from Steam.
 *
 * FFX.exe imports dinput8.dll, so Windows loads this proxy from the game folder (see proxy.cpp).
 * Fahrenheit v1.0.0-alpha12 only runs in a game process created by its own launcher,
 * fahrenheit\bin\fhstage0.exe: stage0 injects fhstage1.dll, which starts .NET and Fahrenheit, and
 * Fahrenheit's hooks call back into fhstage1.dll. So this file does not start Fahrenheit itself:
 * it hands the launch over to stage0, unmodified.
 *
 * In the FFX.exe that Steam started, at the game's entry point (no game code has run yet):
 *   1. check that the Visual C++ Redistributable (x86) and the .NET 10 runtime (x86) are installed,
 *      because stage0 and stage1 cannot tell the player when they are missing;
 *   2. start fhstage0.exe on this FFX.exe, without a console window;
 *   3. wait for that game to close, then exit with its exit code. Steam sees the game running
 *      for the whole session.
 * In the FFX.exe that stage0 started, fhstage1.dll is loaded and this file does nothing.
 *
 * DllMain only patches the first bytes of the entry point with a jump to us: DllMain runs under
 * the Windows loader lock, where starting a process or showing a message box is not safe.
 */

#include <windows.h>
#include <cstdint>
#include <cstring>
#include <string>

#include "nethost.h"

static_assert(sizeof(void*) == 4, "FFX.exe is 32-bit: build the loader for Win32.");

using string_t = std::wstring;

// Read by the inline-asm trampoline, so they are plain globals.
static BYTE  g_entry_saved[5];
static BYTE* g_entry = nullptr;

namespace {
    using get_hostfxr_path_fn = int (NETHOST_CALLTYPE*)(char_t* buffer, size_t* buffer_size, const get_hostfxr_parameters* parameters);

    constexpr wchar_t k_title[] = L"FFX Doom Mode";

    // Set before starting stage0, and inherited by the game stage0 starts: that game must never start stage0 again.
    constexpr wchar_t k_env_relaunched[] = L"FFX_DOOM_RELAUNCHED";

    string_t hex(uint32_t value) {
        wchar_t buf[16];
        swprintf_s(buf, L"0x%08X", value);
        return buf;
    }

    // Tells the player why the mod is off; the game then starts without it. Only called from the entry point.
    void report(const string_t& problem) {
        const string_t text = problem + L"\n\nThe game will start without FFX Doom Mode.";
        MessageBoxW(nullptr, text.c_str(), k_title, MB_OK | MB_ICONWARNING | MB_SETFOREGROUND);
    }

    bool exists(const string_t& path) {
        return GetFileAttributesW(path.c_str()) != INVALID_FILE_ATTRIBUTES;
    }

    string_t exe_path() {
        wchar_t buf[MAX_PATH];
        const DWORD len = GetModuleFileNameW(nullptr, buf, MAX_PATH);
        return (len == 0 || len == MAX_PATH) ? string_t() : string_t(buf, len);
    }

    // FFX-2.exe and the other executables in the game folder import dinput8 too: they get a plain proxy.
    bool host_is_ffx() {
        const string_t exe = exe_path();
        const size_t   sep = exe.find_last_of(L'\\');
        return sep != string_t::npos && _wcsicmp(exe.c_str() + sep + 1, L"FFX.exe") == 0;
    }

    // stage0 injects fhstage1.dll before the game's own imports, so it is already mapped when this DLL loads.
    bool stage1_loaded() {
        return GetModuleHandleW(L"fhstage1.dll") != nullptr;
    }

    bool relaunched() {
        return GetEnvironmentVariableW(k_env_relaunched, nullptr, 0) != 0;
    }

    // stage0, stage1 and minhook.x32.dll link the Visual C++ runtime dynamically.
    bool has_vc_redist() {
        for (const wchar_t* dll : { L"vcruntime140.dll", L"msvcp140.dll" }) {
            const HMODULE module = LoadLibraryW(dll);
            if (module == nullptr) return false;
            FreeLibrary(module);
        }
        return true;
    }

    // Finds .NET the way stage1 does (nethost), then looks for a 10.x Microsoft.NETCore.App in it:
    // fahrenheit\bin\fh.runtimeconfig.json asks for 10.0.0 with rollForward LatestMinor.
    bool has_dotnet_10(const string_t& bin_dir) {
        const HMODULE nethost = LoadLibraryW((bin_dir + L"\\nethost.dll").c_str());
        if (nethost == nullptr) return false;

        const auto get_hostfxr_path = reinterpret_cast<get_hostfxr_path_fn>(GetProcAddress(nethost, "get_hostfxr_path"));
        char_t     fxr_path[MAX_PATH];
        size_t     fxr_size = MAX_PATH;
        const bool found    = get_hostfxr_path != nullptr && get_hostfxr_path(fxr_path, &fxr_size, nullptr) == 0;
        FreeLibrary(nethost);
        if (!found) return false;

        // fxr_path is <dotnet root>\host\fxr\<version>\hostfxr.dll
        string_t root = fxr_path;
        for (int i = 0; i < 4; i++) {
            const size_t sep = root.find_last_of(L'\\');
            if (sep == string_t::npos) return false;
            root.resize(sep);
        }

        WIN32_FIND_DATAW data;
        const HANDLE     find = FindFirstFileW((root + L"\\shared\\Microsoft.NETCore.App\\10.*").c_str(), &data);
        if (find == INVALID_HANDLE_VALUE) return false;
        FindClose(find);
        return true;
    }

    // This process's command line without the program name: stage0 passes it on to the game it starts.
    string_t own_args() {
        const wchar_t* p = GetCommandLineW();
        if (*p == L'"') {
            ++p;
            while (*p != L'\0' && *p != L'"') ++p;
            if (*p == L'"') ++p;
        } else {
            while (*p != L'\0' && *p != L' ' && *p != L'\t') ++p;
        }
        while (*p == L' ' || *p == L'\t') ++p;
        return p;
    }

    // Starts stage0 on this FFX.exe and waits for it to end. False if stage0 could not be started.
    bool run_stage0(const string_t& bin_dir, const string_t& exe, DWORD& exit_code) {
        const string_t stage0 = bin_dir + L"\\fhstage0.exe";

        // fhstage0.exe <target> [-- <target arguments>]
        string_t       cmd  = L"\"" + stage0 + L"\" \"" + exe + L"\"";
        const string_t args = own_args();
        if (!args.empty()) cmd += L" -- " + args;

        SetEnvironmentVariableW(k_env_relaunched, L"1");

        // stage0 finds its DLLs through its working directory, so it starts in fahrenheit\bin.
        // It is a console program, and stage1 attaches to its console: CREATE_NO_WINDOW gives it one without a window.
        STARTUPINFOW        si = {};
        PROCESS_INFORMATION pi = {};
        si.cb = sizeof(si);
        if (!CreateProcessW(stage0.c_str(), cmd.data(), nullptr, nullptr, FALSE, CREATE_NO_WINDOW,
                            nullptr, bin_dir.c_str(), &si, &pi)) {
            const DWORD error = GetLastError();
            SetEnvironmentVariableW(k_env_relaunched, nullptr);
            report(L"Cannot start fahrenheit\\bin\\fhstage0.exe (error " + std::to_wstring(error) + L").\nReinstall the mod.");
            return false;
        }

        CloseHandle(pi.hThread);
        WaitForSingleObject(pi.hProcess, INFINITE);
        if (!GetExitCodeProcess(pi.hProcess, &exit_code)) exit_code = 1;
        CloseHandle(pi.hProcess);
        return true;
    }
}

// Runs on the game's main thread, at its entry point (see fh_entry_trampoline).
static void __cdecl fh_on_entry() {
    // Put the game's own bytes back first: whatever happens below, the game starts unmodified.
    DWORD protect = 0;
    VirtualProtect(g_entry, sizeof(g_entry_saved), PAGE_EXECUTE_READWRITE, &protect);
    std::memcpy(g_entry, g_entry_saved, sizeof(g_entry_saved));
    VirtualProtect(g_entry, sizeof(g_entry_saved), protect, &protect);
    FlushInstructionCache(GetCurrentProcess(), g_entry, sizeof(g_entry_saved));

    if (stage1_loaded() || relaunched()) return; // the game stage0 started: Fahrenheit boots in it

    const string_t exe = exe_path();
    if (exe.empty()) return;

    const string_t game_dir = exe.substr(0, exe.find_last_of(L'\\'));
    const string_t bin_dir  = game_dir + L"\\fahrenheit\\bin";
    if (!exists(bin_dir + L"\\fhstage0.exe")) return; // mod not installed: plain game

    if (!has_vc_redist()) {
        report(L"The Microsoft Visual C++ Redistributable (x86) is missing.\n"
               L"Get it from https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist");
        return;
    }
    if (!has_dotnet_10(bin_dir)) {
        report(L"The .NET 10 Runtime (x86) is missing.\n"
               L"Get it from https://dotnet.microsoft.com/download/dotnet/10.0\n"
               L"(\".NET Runtime\", Windows x86: the game is 32-bit, so the x64 version is not enough).");
        return;
    }

    DWORD exit_code = 0;
    if (!run_stage0(bin_dir, exe, exit_code)) return;

    if (exit_code != 0) {
        const string_t text = L"FINAL FANTASY X closed with error " + hex(exit_code) + L".\n\n"
                              L"Details are in the logs and crash folders inside the fahrenheit folder of the game.";
        MessageBoxW(nullptr, text.c_str(), k_title, MB_OK | MB_ICONERROR | MB_SETFOREGROUND);
    }
    ExitProcess(exit_code);
}

// The patched entry point jumps here. pushfd/pushad keep every register and flag as the Windows
// loader left them, then the jump continues into the game's real entry point.
static __declspec(naked) void fh_entry_trampoline() {
    __asm {
        pushfd
        pushad
        call fh_on_entry
        popad
        popfd
        jmp dword ptr [g_entry]
    }
}

// Called from DllMain: only a memory patch, nothing that loads code.
static void install_entry_hook() {
    BYTE* const base = reinterpret_cast<BYTE*>(GetModuleHandleW(nullptr));
    const auto* dos  = reinterpret_cast<const IMAGE_DOS_HEADER*>(base);
    if (dos->e_magic != IMAGE_DOS_SIGNATURE) return;
    const auto* nt   = reinterpret_cast<const IMAGE_NT_HEADERS*>(base + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE) return;

    BYTE* const entry   = base + nt->OptionalHeader.AddressOfEntryPoint;
    DWORD       protect = 0;
    if (!VirtualProtect(entry, sizeof(g_entry_saved), PAGE_EXECUTE_READWRITE, &protect)) return;

    std::memcpy(g_entry_saved, entry, sizeof(g_entry_saved));
    const auto rel = static_cast<int32_t>(reinterpret_cast<BYTE*>(&fh_entry_trampoline) - (entry + 5));
    entry[0] = 0xE9; // jmp rel32
    std::memcpy(entry + 1, &rel, sizeof(rel));
    g_entry = entry;

    VirtualProtect(entry, sizeof(g_entry_saved), protect, &protect);
    FlushInstructionCache(GetCurrentProcess(), entry, sizeof(g_entry_saved));
}

BOOL APIENTRY DllMain(HMODULE module, DWORD reason, LPVOID) {
    if (reason == DLL_PROCESS_ATTACH) {
        DisableThreadLibraryCalls(module);
        // Inside the Windows loader: only the entry point patch here, the work waits for the entry point.
        if (host_is_ffx() && !stage1_loaded() && !relaunched()) install_entry_hook();
    }
    return TRUE;
}
