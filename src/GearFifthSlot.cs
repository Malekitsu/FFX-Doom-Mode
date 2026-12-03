using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fahrenheit;
using Fahrenheit.FFX;
using Windows.Win32.System.Memory;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// A 5th ability slot on gear. PROTOTYPE (2026-12-03): the 5th slot shows in the ability popup and in the menus'
// ability rows, its ability works on the stats (MsSetSaveParam) and in battle (MsSetRamChrParam), monster drops can
// have it (GearDrops.cs) and Customize fills it once the 4 are full. With FifthSlotProbe the log says which patched
// function draws which piece.
//
// The game's gear entry (Equipment, 0x16 bytes) has room for 4 abilities, and the save has no room for bigger
// entries. The 5th slot is kept in byte 7 of the entry, which the game never uses (0 in every piece of 200 test
// saves, skipped when the game makes a piece); every copy and swap the game does moves it with the piece.
//   0: no 5th slot. 0xFF: an empty 5th slot. Else: the ability's index in a_ability.bin + 1.
// Only a piece with 4 slots can have a 5th.
//
// The game reads a piece's abilities in place, 4 in a row from +0x0E. The places patched here read instead a copy
// of the piece with a 5th ability right after the 4 (at +0x16, where the next piece starts in the inventory) and
// 5 slots when it has a 5th slot.
public unsafe partial class MyModule
{
    private const bool FifthSlotProbe = true; // debug: log what the patched places draw. Must be false in a release.

    private const byte FifthSlotNone  = 0;
    private const byte FifthSlotEmpty = 0xFF;
    private const byte GearSlotsWithFifth = GearMaxSlots + 1;

    private static bool hasFifthSlot(Equipment* gear) => gear->__0x7 != FifthSlotNone && gear->slot_count == GearMaxSlots;

    // NoAbility when the 5th slot is empty.
    private static ushort fifthAbility(Equipment* gear) =>
        gear->__0x7 == FifthSlotEmpty ? NoAbility : (ushort)(AbilityIdBase + gear->__0x7 - 1);

    private static void setFifthAbility(Equipment* gear, ushort ability)
    {
        int value = ability == NoAbility ? FifthSlotEmpty : ability - AbilityIdBase + 1;
        if (value <= FifthSlotNone || value > FifthSlotEmpty)
        {
            logger.Error($"Fifth slot: ability 0x{ability:X4} does not fit in the 5th slot");
            return;
        }
        gear->__0x7 = (byte)value;
    }

    // A piece's ability slot 0..4, the 5th slot (4) included.
    private static ushort gearAbility(Equipment* gear, int slot) =>
        slot < GearMaxSlots ? gear->abilities[slot] : fifthAbility(gear);

    private static void setGearAbility(Equipment* gear, int slot, ushort ability)
    {
        if (slot < GearMaxSlots) gear->abilities[slot] = ability;
        else                     setFifthAbility(gear, ability);
    }

    // ---- the copies the patched places read --------------------------------------------------------------------

    private const int GearViewSize = 0x18; // Equipment + the 5th ability
    private const int GearViewRing = 4;    // copies per place: MsSetRamChrParam holds the weapon and the armor at once
    private const int ViewStats = 0, ViewBattle = 1, ViewPopup = 2, ViewRows = 3, ViewList4BD020 = 4, ViewList4D02E0 = 5,
                      ViewCustomize = 6, ViewCanCustomize = 7, ViewRecipes = 8, GearViewPlaces = 9;

    private static readonly byte* gearViews    = (byte*)NativeMemory.AllocZeroed(GearViewPlaces * GearViewRing * GearViewSize);
    private static readonly int[] gearViewNext = new int[GearViewPlaces];
    private static bool fifthSlotPatched;

    private static Equipment* gearView(Equipment* gear, int place)
    {
        if (gear == null) return null;

        int ring = gearViewNext[place];
        gearViewNext[place] = (ring + 1) % GearViewRing;
        Equipment* view  = (Equipment*)(gearViews + (place * GearViewRing + ring) * GearViewSize);
        ushort*    fifth = (ushort*)((byte*)view + sizeof(Equipment));

        // The game's slot_count fix-up (0x398EB0, run by the menu functions) then works on the copy: it only
        // changes a piece with more abilities than slots, which nothing makes.
        *view = *gear;
        if (hasFifthSlot(gear))
        {
            view->slot_count = GearSlotsWithFifth;
            *fifth = fifthAbility(gear);
        }
        else *fifth = NoAbility;
        return view;
    }

    // ---- the patched places ------------------------------------------------------------------------------------

    // FFX.exe offsets (disassembly address - 0x400000), found on 2026-12-03 in the FFX.exe Fahrenheit alpha12 supports.
    private const nint MsGetSaveWeaponAt = 0x3ABBD0;

    // Calls to MsGetSaveWeapon that get the copy instead. Each is a 5-byte "call rel32".
    private const nint StatsGearCall  = 0x3866B6; // MsSetSaveParam: weapon, then armor
    private const nint BattleGearCall = 0x39C75D; // MsSetRamChrParam: weapon and armor
    private const nint PopupGearCall  = 0x4F34CE; // the ability popup (0x4F34C0): one row per slot, it grows by itself
    // Three more menus' ability rows, each with its own call (found after the first test: the Equip menu shows 4).
    private const nint List4BD020GearCall = 0x4BD16B; // rows of a piece from a list at 0x25CC580; one row per slot
    private const nint List4D02E0GearCall = 0x4D02FD; // rows of the piece at 0x186A630
    private const nint CustomizeGearCall  = 0x4D6408; // rows of a piece of the Customize list (0x186AA38, as 0x4D5830)
    // Customize takes a piece as full when its last slot has an ability (0x4BF720 reads slot slot_count - 1): with the
    // copy, the last slot is the 5th. Found on 2026-12-03 after the first test ("Cannot customize any further").
    private const nint CanCustomizeGearCall = 0x4D575B; // 0x4D5750 (FhCall.FUN_004d5750): can the piece take one more?
    private const nint RecipesGearCall      = 0x4D6DE5; // 0x4D6DD0: the piece whose recipe list 0x4C2390 makes (case 5)

    // The one call of the function that puts the chosen ability in the first empty one of the piece's slots. It
    // writes the piece itself, so it is not given the copy: customizeAbility takes the call's place.
    private const nint CustomizeApplyCall = 0x4D5C09; // in 0x4D5830
    private const nint CustomizeApplyAt   = 0x4D5680;

    // Loops of exactly 4 abilities that read 5: "mov ecx/ebx/edi, 4", the offset of the 4 (imm32).
    private static readonly (nint at, byte opcode)[] FifthSlotLoops =
    [
        (0x3866C7, 0xB9), // MsSetSaveParam
        (0x39C884, 0xB9), // MsSetRamChrParam
        (0x4D8B33, 0xBB), // the menus' ability rows (0x4D8AA0, FhCall.FUN_004d8aa0): only through h_GearAbilityRows
        (0x4D03CD, 0xBF), // the rows of 0x4D02E0
        (0x4D64E8, 0xBB), // the Customize rows (0x4D63F0)
    ];

    // Items > Equipment (0x4D8AA0) has two panels of rows, one above the other: at the game's step of 68 (a row 60
    // high, then 8 empty) the upper panel's 5th row ends under the lower panel's title. There the rows are packed:
    // the step loads ("fld dword ptr [addr]", the offset of addr) read the row height instead, so each row starts
    // where the last ends. For every piece in that screen, so both panels keep the same spacing.
    private const nint RowStepAt   = 0x75EEC0; // float 68
    private const nint RowHeightAt = 0x73EB9C; // float 60, the height the same function gives each row
    private static readonly nint[] PackedRowSteps =
    [
        0x4D8B00, // the slot frames
        0x4D8B81, // the abilities
    ];

    // After the hooks: the ability rows read 5 abilities only through h_GearAbilityRows, which gives them the copy.
    // A place that is not the game's own code means another FFX.exe: nothing is changed then.
    private static void patchFifthSlot()
    {
        // The call, the function it calls in the game, the function it calls instead.
        (nint call, nint original, nint target)[] calls =
        [
            (StatsGearCall,  MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForStats),
            (BattleGearCall, MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForBattle),
            (PopupGearCall,  MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForPopup),
            (List4BD020GearCall, MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForList4BD020),
            (List4D02E0GearCall, MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForList4D02E0),
            (CustomizeGearCall,  MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForCustomize),
            (CanCustomizeGearCall, MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForCanCustomize),
            (RecipesGearCall,      MsGetSaveWeaponAt, (nint)(delegate* unmanaged[Cdecl]<uint, nint, Equipment*>)&gearForRecipes),
            (CustomizeApplyCall,   CustomizeApplyAt,  (nint)(delegate* unmanaged[Cdecl]<Equipment*, int, void>)&customizeAbility),
        ];

        foreach ((nint call, nint original, nint _) in calls)
        {
            if (FhUtil.get_at<byte>(call) == 0xE8 && FhUtil.get_at<int>(call + 1) == (int)(original - (call + 5))) continue;
            logger.Error($"Fifth slot not applied: FFX.exe+0x{call:X} is not a call to FFX.exe+0x{original:X}");
            return;
        }
        foreach ((nint at, byte opcode) in FifthSlotLoops)
        {
            if (FhUtil.get_at<byte>(at - 1) == opcode && FhUtil.get_at<int>(at) == GearMaxSlots) continue;
            logger.Error($"Fifth slot not applied: FFX.exe+0x{at - 1:X} is not a loop of 4");
            return;
        }
        foreach (nint at in PackedRowSteps)
        {
            if (FhUtil.get_at<ushort>(at - 2) == 0x05D9 && FhUtil.get_at<int>(at) == (int)(nint)FhUtil.ptr_at<byte>(RowStepAt)) continue;
            logger.Error($"Fifth slot not applied: FFX.exe+0x{at - 2:X} is not the load of the row step");
            return;
        }

        foreach ((nint call, nint _, nint target) in calls)
        {
            int* rel = FhUtil.ptr_at<int>(call + 1);
            using (new FhVirtualProtectScope<int>(rel, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE))
                *rel = (int)(target - ((nint)FhUtil.ptr_at<byte>(call) + 5));
        }
        foreach ((nint at, byte _) in FifthSlotLoops)
        {
            int* count = FhUtil.ptr_at<int>(at);
            using (new FhVirtualProtectScope<int>(count, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE)) *count = GearSlotsWithFifth;
        }
        foreach (nint at in PackedRowSteps)
        {
            int* operand = FhUtil.ptr_at<int>(at);
            using (new FhVirtualProtectScope<int>(operand, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE))
                *operand = (int)(nint)FhUtil.ptr_at<byte>(RowHeightAt);
        }

        fifthSlotPatched = true;
        logger.Info("Fifth slot: stats, battle, ability popup, four menus' ability rows and Customize read 5 slots; " +
                    "Items > Equipment rows packed");
    }

    // The calls above take MsGetSaveWeapon's place: same arguments, the copy of the piece it returns.
    // Stats and battle run for every character: the probe logs there only the pieces with a 5th slot.
    private static Equipment* gearFor(uint gear_id, nint ref_name, int view, string place, bool probe_all)
    {
        Equipment* gear = FhCall.MsGetSaveWeapon.fnptr!(gear_id, ref_name);
        if (gear != null && (probe_all || hasFifthSlot(gear))) probe(place, gear);
        return gearView(gear, view);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForStats(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewStats, "stats (MsSetSaveParam)", probe_all: false);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForBattle(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewBattle, "battle (MsSetRamChrParam)", probe_all: false);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForPopup(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewPopup, "ability popup (0x4F34C0)", probe_all: true);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForList4BD020(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewList4BD020, "ability rows (0x4BD020)", probe_all: true);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForList4D02E0(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewList4D02E0, "ability rows (0x4D02E0)", probe_all: true);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForCustomize(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewCustomize, "Customize ability rows (0x4D63F0)", probe_all: true);

    // Run for every row of the Customize list: the probe logs there only the pieces with a 5th slot.
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForCanCustomize(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewCanCustomize, "Customize: can take one more (0x4D5750)", probe_all: false);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static Equipment* gearForRecipes(uint gear_id, nint ref_name) =>
        gearFor(gear_id, ref_name, ViewRecipes, "Customize recipe list (0x4C2390)", probe_all: true);

    // In place of the game's 0x4D5680(piece, ability): with the 4 slots full and an empty 5th, the ability goes in
    // the 5th. The game's function then runs as always: with no empty slot among the 4 it writes nothing, and it
    // ends with the stats of every character (MsSetSaveParamAll), the 5th ability's included.
    // The recipe list checks a new ability against the 4 only (a fixed loop, 0x4C28B7): enough, as the 5th is
    // filled only after the 4 (drops and Customize fill the slots in order; only DebugGear skips some).
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void customizeAbility(Equipment* gear, int ability)
    {
        if (gear != null && hasFifthSlot(gear) && fifthAbility(gear) == NoAbility)
        {
            bool four_full = true;
            for (int slot = 0; slot < GearMaxSlots; slot++)
                if (gear->abilities[slot] is 0 or NoAbility) four_full = false; // the game's empty slot: 0 or 0xFF
            if (four_full)
            {
                setFifthAbility(gear, (ushort)ability);
                probe("Customize apply into the 5th slot (0x4D5680)", gear);
            }
        }
        ((delegate* unmanaged[Cdecl]<Equipment*, int, void>)FhUtil.ptr_at<byte>(CustomizeApplyAt))(gear, ability);
    }

    // The menus' ability rows of a piece: the slot frames, then the abilities. Both callers draw the two panels of
    // Items > Equipment, where the rows are packed (PackedRowSteps). The empty band the game leaves between a
    // panel's title and its first row is the same as between two rows (step - height, 8): the rows move up by it.
    // y is already on the UI's own scale: the band is converted the way the callers convert their positions.
    public void h_GearAbilityRows(float x, float y, Equipment* gear)
    {
        if (!fifthSlotPatched)
        {
            FhCall.FUN_004d8aa0.chain_from(h_GearAbilityRows).fnptr!(x, y, gear);
            return;
        }

        probe("ability rows (0x4D8AA0)", gear);
        float band = FhUtil.get_at<float>(RowStepAt) - FhUtil.get_at<float>(RowHeightAt);
        FhCall.FUN_004d8aa0.chain_from(h_GearAbilityRows).fnptr!(x, y - FhCall.graphicUiRemapY2.fnptr!(band), gearView(gear, ViewRows));
    }

    // ---- probe ---------------------------------------------------------------------------------------------------

    // The other two places MsGetSaveWeapon reads (gear ids 0xBnnn and 0x7nnn): the battle spoils and a list of 8
    // not identified yet.
    private const nint SpoilsGearAt = 0x1F10DDE, OtherGearListAt = 0x1F10F9E;
    private const int  GearListSize = 8;
    private const long ProbeQuietMs = 5000; // a piece drawn every frame is logged again only after this

    private static readonly Dictionary<(string, nint), long> probeLogged = new();

    // Called from the game's own calls: an exception here would end the game, so the log is best effort.
    private static void probe(string place, Equipment* gear)
    {
        if (!FifthSlotProbe || gear == null) return;
        try
        {
            long now = Environment.TickCount64;
            if (probeLogged.TryGetValue((place, (nint)gear), out long last) && now - last < ProbeQuietMs) return;
            probeLogged[(place, (nint)gear)] = now;

            string fifth = hasFifthSlot(gear) ? $", 5th slot 0x{fifthAbility(gear):X4}" : "";
            logger.Info($"Fifth slot probe: {place} reads {gearPlace(gear)}: {gear->slot_count} slots{fifth}");
        }
        catch { }
    }

    private static string gearPlace(Equipment* gear)
    {
        int  size      = sizeof(Equipment);
        long inventory = (byte*)gear - (byte*)&Globals.save_data->equipment[0];
        long spoils    = (byte*)gear - FhUtil.ptr_at<byte>(SpoilsGearAt);
        long other     = (byte*)gear - FhUtil.ptr_at<byte>(OtherGearListAt);
        if (inventory >= 0 && inventory < GearInventorySize * size) return $"inventory #{inventory / size}";
        if (spoils    >= 0 && spoils    < GearListSize * size)      return $"spoils #{spoils / size}";
        if (other     >= 0 && other     < GearListSize * size)      return $"list 0x7000 #{other / size}";
        return $"a piece at FFX.exe+0x{(byte*)gear - FhUtil.ptr_at<byte>(0):X}";
    }
}
