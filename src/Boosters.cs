using Fahrenheit;

namespace ffx_doom;

// Two of the game's boosters are gone: the one that keeps the party's HP and MP full, and "no encounters".
// The game handles its boosters in one function (FFX.exe 0x257140, every frame), each with a key read by a small
// function that returns 1 when the key was pressed. Read on 2026-12-04:
//   - Full HP/MP ("Invincible" in the config, the invincible.swf icon): the key flips a flag (0xEFB7CC), and while it
//     is on every turn of a party member starts with HP and MP refilled (0x384720, called from the turn code at 0x392C12).
//     The flag starts at 0 and nothing else sets it: with its key never pressed it stays off.
//   - Encounters ("EncounterRate"): the key moves a mode (0x8421D8) 1 -> 2 -> 0 -> 1, normal -> double -> none, read
//     by MsBattleEncountExe (0x380D73). The mode starts at 1. Double encounters stay: the key now goes 1 -> 2 -> 1.
// The other boosters (speed, auto-battle) are left as they are.
public unsafe partial class MyModule
{
    private const nint EncounterModeAt  = 0x8421D8; // int: 0 no encounters, 1 normal, 2 double
    private const int  EncounterNormal  = 1, EncounterDouble = 2;

    // The full HP/MP booster's key reads as never pressed.
    public int h_InvincibleBoosterKey()
    {
        InvincibleBoosterKey.chain_from(h_InvincibleBoosterKey).fnptr!(); // the game's own bookkeeping of the key
        return 0;
    }

    // From double encounters the game's next step is none: the mode goes back to normal instead. The key then reads as
    // not pressed, so the game shows no "encounters off" message; its icon follows the mode on the next frame.
    public int h_EncounterBoosterKey()
    {
        int  pressed = EncounterBoosterKey.chain_from(h_EncounterBoosterKey).fnptr!();
        int* mode    = FhUtil.ptr_at<int>(EncounterModeAt);
        if (pressed == 0 || *mode != EncounterDouble) return pressed;

        *mode = EncounterNormal;
        return 0;
    }
}
