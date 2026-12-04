using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fahrenheit;
using Windows.Win32.System.Memory;

namespace ffx_doom;

// Battle menus without their opening wait.
// Every page of the battle menu (the main list, the sub-menus, Switch, Overdrive...) runs on one timer: the seconds
// since the page opened. The game keeps 8 pages at 0x133C9E4, 0xF0 apart, and moves each through open -> run ->
// close in one loop (FFX.exe 0x49AED2): "open" reads the clock into the page's start time (+0x48), "run" sets
// the timer (+0x4C) to now - start every frame. Read by 2026-12-04, the pages use that timer to:
//   - slide in for 0.20 s (0x4A2DE2, 0x4A3120, 0x4A36C2, 0x4A4A09, 0x4A6AA2);
//   - fade their rows in from 0.20 to 0.50 s ((timer - 0.20) / 0.30: 0x4A46E3, 0x4A4E34, 0x4A50CF, 0x4A536A...);
//   - read no button before 0.30 s (0x4A87A0, 0x4A8AC0, 0x4A8B20) or 0.45 s (0x4A8A40, 0x4A8A80, 0x4A8AF0,
//     0x4A8B50, 0x4A8B90), and draw some parts only after 0.30 or 0.50 s (0x49F837, 0x4A6E8F, 0x4A791B, 0x4A80EB).
// So every page ignores the buttons for 0.30-0.45 s after it appears: the delay felt at each step of a command.
// Here the start time is read BattleMenuSkip seconds in the past, at the one call that reads the clock for it: the
// page opens as if that much time had already gone by, and every step of its timeline moves forward the same.
// On or off: the "Battle Menu Latency Fix" option (Settings.cs), read when the mod starts.
public unsafe partial class MyModule
{
    // All of it: the last step of a page's opening ends at 0.50 s.
    private const double BattleMenuSkip = 0.5;

    // The page loop's "open" step: "call clock" (E8 rel32), then fstp [esi+48h] stores the start time.
    private const nint MenuPageStartCall = 0x49AEF6;
    private const nint GameClockAt       = 0x241410; // the game's clock in seconds, returned on the x87 stack

    // A place that is not the game's own code means another FFX.exe: nothing is changed then.
    private static void patchBattleMenuSpeed()
    {
        if (!BattleMenuLatencyFix.On) return;

        if (FhUtil.get_at<byte>(MenuPageStartCall) != 0xE8 ||
            FhUtil.get_at<int>(MenuPageStartCall + 1) != (int)(GameClockAt - (MenuPageStartCall + 5)))
        {
            logger.Error($"Battle menu speed not applied: FFX.exe+0x{MenuPageStartCall:X} is not the call to the clock");
            return;
        }

        nint target = (nint)(delegate* unmanaged[Cdecl]<double>)&menuPageStartTime;
        int* rel    = FhUtil.ptr_at<int>(MenuPageStartCall + 1);
        using (new FhVirtualProtectScope<int>(rel, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE))
            *rel = (int)(target - ((nint)FhUtil.ptr_at<byte>(MenuPageStartCall) + 5));
        logger.Info($"Battle Menu Latency Fix: each page opens {BattleMenuSkip:0.##} s ahead in its timeline");
    }

    // In place of the clock, for a page that opens: the time BattleMenuSkip seconds ago.
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static double menuPageStartTime() =>
        ((delegate* unmanaged[Cdecl]<double>)FhUtil.ptr_at<byte>(GameClockAt))() - BattleMenuSkip;
}
