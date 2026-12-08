using System.Runtime.InteropServices;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

public unsafe partial class MyModule
{
    // Game functions Fahrenheit does not name yet. The offsets are for the Steam FFX.exe that Fahrenheit alpha12 supports
    // (depot manifest 1235377778411650212); they were mapped from the 2015 build and tested in game on 2026-11-29.
    // The other hooks use Fahrenheit's own FhCall handles, whose addresses Fahrenheit maintains.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_MsSetRamChr(nint param_1, uint chr_id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_ChangeSphereGrid(byte* save_sphere_grid);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_ChangeNode(int param_1, int node_idx);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint d_MsCalcDamageCommand(Chr* param_1, Chr* target, PCommand* command, nint dmg_formula, int power, byte target_status__0x606, int targetted_stat, int should_vary, uint* param_9, uint* param_10, int dmg);

    internal static FhCallHandle<d_MsSetRamChr>         MsSetRamChr         => new(new FhCallLocation("FFX.exe", 0x39B4F0));
    internal static FhCallHandle<d_ChangeSphereGrid>    ChangeSphereGrid    => new(new FhCallLocation("FFX.exe", 0x653DE0));
    internal static FhCallHandle<d_ChangeNode>          ChangeNode          => new(new FhCallLocation("FFX.exe", 0x648740));
    internal static FhCallHandle<d_MsCalcDamageCommand> MsCalcDamageCommand => new(new FhCallLocation("FFX.exe", 0x389BF0));

    // Takes sphere levels from a character to move on the grid: available - amount, spent + amount (clamped to 101). Returns 0, or -1 if there are not enough.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_SpendSphereLevels(int chr_id, int amount);

    internal static FhCallHandle<d_SpendSphereLevels> SpendSphereLevels => new(new FhCallLocation("FFX.exe", 0x386EF0));

    // Sphere Grid functions, found in the same FFX.exe on 2026-11-30 (see gridreset.cs).
    // AbmapUseItem is the use of any sphere on the grid: it checks the node, takes the item and applies it.
    // AbmapUseSphere is what it calls for a sphere whose Sphere.special_role is not 0: keys, stat spheres, the four warp spheres, Clear Sphere.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_AbmapUseItem(int chr_id, int node_idx, int item_id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_AbmapUseSphere(int special_role, int node_idx, int chr_id);

    // Whether a sphere with this special_role can be used on a node. Asked to show the possible targets, and again on use.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_AbmapCanUseSphere(int special_role, int node_idx, SphereGridNodeType* node_type, int chr_id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_AbmapVoid();

    internal static FhCallHandle<d_AbmapUseItem>   AbmapUseItem        => new(new FhCallLocation("FFX.exe", 0x65BCA0));
    internal static FhCallHandle<d_AbmapUseSphere> AbmapUseSphere      => new(new FhCallLocation("FFX.exe", 0x65CF30));
    internal static FhCallHandle<d_AbmapCanUseSphere> AbmapCanUseSphere => new(new FhCallLocation("FFX.exe", 0x65D120));
    internal static FhCallHandle<d_AbmapVoid>      AbmapStoreToSave    => new(new FhCallLocation("FFX.exe", 0x65BB70)); // grid on screen -> save data
    internal static FhCallHandle<d_AbmapVoid>      AbmapRefreshMenus   => new(new FhCallLocation("FFX.exe", 0x647210)); // ability lists of the grid screen

    // Whether the battle shows the enemy's data (Sensor): 0 no, -1 yes. Found in the same FFX.exe on 2026-11-30 (see abilities.cs).
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_SensorActive();

    internal static FhCallHandle<d_SensorActive> SensorActive => new(new FhCallLocation("FFX.exe", 0x38F9E0));

    // The damage of an attack with elements against a target: x1.5 per weakness, else full, half, none or negative (absorbed).
    // It only reads the target's elemental flags. One caller, in the damage calculation. Found on 2026-11-30 (see abilities.cs).
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_ElementalDamage(Chr* target, Command* command, int elements, int damage);

    internal static FhCallHandle<d_ElementalDamage> ElementalDamage => new(new FhCallLocation("FFX.exe", 0x38A360));

    // Turn order, found in the same FFX.exe on 2026-12-03 (see ctb.cs).
    // The delay of an action for a fighter: tick x rank, halved while Haste lasts, doubled while Slow lasts, 0..255.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_ActionDelay(Chr* chr, int rank, int haste_turns, int slow_turns);

    // The end of a fighter's turn: takes the turn off the game's list and adds the action's delay to the fighter's counter.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_TurnEnd(int chr_id, int cue_idx, int arg3, int arg4);

    // Sets one fighter's counter to 0 and the others' in the party to the delay of that fighter's action.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_OthersDelay(int chr_id, Chr* chr);

    // Haste and Slow on a delay: halved while Haste lasts (rounded down), doubled while Slow lasts, 0..255. Called by
    // the delay of an action (above, replaced by h_ActionDelay) and twice by the first turn of a battle (0x38DED0).
    // Found on 2026-12-04.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_HasteSlowDelay(Chr* chr, int delay, int haste_turns, int slow_turns);

    internal static FhCallHandle<d_ActionDelay> ActionDelay => new(new FhCallLocation("FFX.exe", 0x38D1D0));
    internal static FhCallHandle<d_TurnEnd>     TurnEnd     => new(new FhCallLocation("FFX.exe", 0x3B20E0));
    internal static FhCallHandle<d_OthersDelay> OthersDelay => new(new FhCallLocation("FFX.exe", 0x3B1AA0));

    internal static FhCallHandle<d_HasteSlowDelay> HasteSlowDelay => new(new FhCallLocation("FFX.exe", 0x38C150));

    // The start of a battle: sets every fighter's first turn (0x38DED0, see ctb.cs). One caller (0x3840FB, the battle's
    // setup), so once a battle, after the fighters' statuses are set. mode: how the first turns vary.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_BattleFirstTurns(int mode);

    internal static FhCallHandle<d_BattleFirstTurns> BattleFirstTurns => new(new FhCallLocation("FFX.exe", 0x38DED0));

    // The start (Init) of the battle scripts' call btlOff (ATEL 0x703C; alpha12's FhCall.AtelFn_Btl_03C_Init has the same
    // address), read on 2026-12-08 (see patches.cs, the Sinscales on the S.S. Liki): pops its int argument off the
    // script's stack and, unless its busy byte is set, asks the battle's event for it; *storage = 0 when nothing was asked.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_AtelCallInit(nint work, int* storage, int* stack);

    internal static FhCallHandle<d_AtelCallInit> BtlOffInit => new(new FhCallLocation("FFX.exe", 0x3A5540));

    // The Sphere Grid's move search, read on 2026-12-08 (see GridMoveCost.cs): from a character's node, the lowest sum of
    // link weights to every node, up to levels x 4. Hooked only by patchGridMoveCost, after its checks.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_GridMoveSearch(int start_node, int levels, int chr_id);

    internal static FhCallHandle<d_GridMoveSearch> GridMoveSearch => new(new FhCallLocation("FFX.exe", 0x6474D0));

    // A command's MP cost in battle, found in the same FFX.exe on 2026-12-03 (see Blood Magic in NewAbilities.cs).
    // The cost (MsGetCommandMP), or -1 when the fighter's MP can't pay it plus extra_mp or the command can't be used.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_CommandMpCheck(int chr_id, Command* command, int extra_mp);

    // A fighter's turn gets its command ready: asks the cost above, compares it with the MP once more and keeps it
    // at Chr+0x6CC. -1: the command goes ahead; 0: it doesn't. The turn's first byte is the fighter's id.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_CommandPrepare(byte* turn, int arg2);

    // Called by TurnEnd: takes the cost kept at Chr+0x6CC from the MP, and the overdrive gauge's cost.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_CommandPay(int chr_id);

    internal static FhCallHandle<d_CommandMpCheck> CommandMpCheck => new(new FhCallLocation("FFX.exe", 0x38C690));
    internal static FhCallHandle<d_CommandPrepare> CommandPrepare => new(new FhCallLocation("FFX.exe", 0x38AB20));
    internal static FhCallHandle<d_CommandPay>     CommandPay     => new(new FhCallLocation("FFX.exe", 0x38E5A0));

    // The spoils of one dead monster (one caller, 0x38C952): its two items, each with its own roll, then one piece of
    // gear if rand % 255 < loot->drop_chance_equipment (BattleRewards_AddGear). overkill picks the overkill item list.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_SpoilsRoll(int killer_id, Chr* mon, ChrLoot* loot, int overkill, int flags);

    internal static FhCallHandle<d_SpoilsRoll> SpoilsRoll => new(new FhCallLocation("FFX.exe", 0x3990D0));

    // The spoils screen's Equipment column (one caller, 0x4BC0E8, every frame); x_offset slides it in.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_SpoilsGearColumn(int x_offset);

    internal static FhCallHandle<d_SpoilsGearColumn> SpoilsGearColumn => new(new FhCallLocation("FFX.exe", 0x4BBED0));

    // The keys of two of the game's boosters (Boosters.cs), found on 2026-12-04: 1 when the key was pressed this frame.
    // One caller each, the booster handler at 0x257140.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_BoosterKey();

    internal static FhCallHandle<d_BoosterKey> InvincibleBoosterKey => new(new FhCallLocation("FFX.exe", 0x2F76C0));
    internal static FhCallHandle<d_BoosterKey> EncounterBoosterKey  => new(new FhCallLocation("FFX.exe", 0x2F75C0));

    // A fighter's KO (StatBuffs.cs), found on 2026-12-04. One caller, the game's KO handling (0x38C8BF), which sets the
    // KO flag right after: clears every status and the stacks of Cheer, Aim, Focus, Reflex, Luck and Jinx
    // (Chr+0x65E..0x663), then sets bit 0 of the status word to ko_bit's.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void d_KoClearStatuses(int chr_id, int ko_bit);

    internal static FhCallHandle<d_KoClearStatuses> KoClearStatuses => new(new FhCallLocation("FFX.exe", 0x39A190));

    // The hit check of an action on one target (StatBuffs.cs), found on 2026-12-04. One caller (0x38E854), in the function
    // that applies an action to each target: 0 hit; 1 miss (the game shows Miss and skips the action's effects on
    // that target); 2 for an action that misses living targets. It reads the command's accuracy formula, Accuracy,
    // Evasion and Luck, and the Aim, Reflex, Luck and Jinx stacks. info: a per-target record of the caller.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_HitCheck(Chr* attacker, Chr* target, Command* command, byte* info, int mode);

    internal static FhCallHandle<d_HitCheck> HitCheck => new(new FhCallLocation("FFX.exe", 0x38A890));

    // The critical hit check of an action on one target (StatBuffs.cs), found on 2026-12-04. One caller (0x38E970), the
    // same function as HitCheck's. For a command that can crit: a crit when rand % 101 < attacker's Luck - target's
    // Luck + crit bonus (gear's or the command's) + attacker's Luck stacks + target's Jinx stacks; then flags |= 0x100
    // and the damage it returns is doubled.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int d_CritCheck(Chr* attacker, Chr* target, Command* command, uint* flags, int damage);

    internal static FhCallHandle<d_CritCheck> CritCheck => new(new FhCallLocation("FFX.exe", 0x389690));

    // Each handler calls the rest of its chain with chain_from(<the handler itself>). Fahrenheit finds a hook's
    // place in the chain by the method and its object, not by one particular delegate, and keeps the hook alive.
    private bool applyHooks()
    {
        return FhCall.MsApUp.hook(this, HMsApUp)
            && MsSetRamChr.hook(this, doomMonsters)
            && ChangeSphereGrid.hook(this, SphereGridChange.change_sphere_grid)
            && ChangeNode.hook(this, changeGridNode)
            && FhCall.FUN_003917d0.hook(this, battleEnded)
            && FhCall.MsSetSaveParam.hook(this, h_MsSetSaveParam)
            && MsCalcDamageCommand.hook(this, h_MsCalcDamageCommand)
            && SpendSphereLevels.hook(this, h_SpendSphereLevels)
            && AbmapUseItem.hook(this, h_AbmapUseItem)
            && AbmapUseSphere.hook(this, h_AbmapUseSphere)
            && AbmapCanUseSphere.hook(this, h_AbmapCanUseSphere)
            && FhCall.MsSaveItemUse.hook(this, h_MsSaveItemUse)
            && FhCall.MsGetCommandMP.hook(this, h_MsGetCommandMP)
            && SensorActive.hook(this, h_SensorActive)
            && ElementalDamage.hook(this, h_ElementalDamage)
            && FhCall.MsBattleEncountExe.hook(this, h_MsBattleEncountExe)
            && ActionDelay.hook(this, h_ActionDelay)
            && TurnEnd.hook(this, h_TurnEnd)
            && OthersDelay.hook(this, h_OthersDelay)
            && HasteSlowDelay.hook(this, h_HasteSlowDelay)
            && SpoilsRoll.hook(this, h_SpoilsRoll)
            && SpoilsGearColumn.hook(this, h_SpoilsGearColumn)
            && FhCall.BattleRewards_AddGear.hook(this, h_BattleRewardsAddGear)
            && FhCall.FUN_004d8aa0.hook(this, h_GearAbilityRows)
            && CommandMpCheck.hook(this, h_CommandMpCheck)
            && CommandPrepare.hook(this, h_CommandPrepare)
            && CommandPay.hook(this, h_CommandPay)
            && FhCall.MsSetSaveStartGame.hook(this, h_MsSetSaveStartGame)
            && InvincibleBoosterKey.hook(this, h_InvincibleBoosterKey)
            && EncounterBoosterKey.hook(this, h_EncounterBoosterKey)
            && HitCheck.hook(this, h_HitCheck)
            && CritCheck.hook(this, h_CritCheck)
            && KoClearStatuses.hook(this, h_KoClearStatuses)
            && BattleFirstTurns.hook(this, h_BattleFirstTurns)
            && BtlOffInit.hook(this, h_BtlOffInit)
            ;
    }
}
