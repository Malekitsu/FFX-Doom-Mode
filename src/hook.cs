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

    // One delegate per hook. The same instance installs the hook (hook) and later finds the hook's place
    // in the chain to call the original function (chain_from). Fahrenheit keeps it alive once hooked.
    internal static FhCall.d_MsApUp         hook_MsApUp               = null!;
    internal static d_MsSetRamChr           hook_MsSetRamChr          = null!;
    internal static d_ChangeSphereGrid      hook_ChangeSphereGrid     = null!;
    internal static d_ChangeNode            hook_ChangeNode           = null!;
    internal static FhCall.d_eiAbmParaGet   hook_CalcCharacterStats   = null!;
    internal static FhCall.d_MsBattleExe    hook_BattleStart          = null!;
    internal static FhCall.d_FUN_003917d0   hook_BattleEnd            = null!;
    internal static FhCall.d_MsSetSaveParam hook_MsSetSaveParam       = null!;
    internal static d_MsCalcDamageCommand   hook_MsCalcDamageCommand  = null!;
    internal static d_SpendSphereLevels     hook_SpendSphereLevels    = null!;
    internal static d_AbmapUseItem          hook_AbmapUseItem         = null!;
    internal static d_AbmapUseSphere        hook_AbmapUseSphere       = null!;
    internal static d_AbmapCanUseSphere     hook_AbmapCanUseSphere    = null!;
    internal static FhCall.d_MsSaveItemUse  hook_MsSaveItemUse        = null!;
    internal static FhCall.d_MsGetCommandMP hook_MsGetCommandMP       = null!;
    internal static d_SensorActive          hook_SensorActive         = null!;
    internal static d_ElementalDamage       hook_ElementalDamage      = null!;
    internal static FhCall.d_MsBattleEncountExe hook_MsBattleEncountExe = null!;

    private void createHookDelegates()
    {
        hook_MsApUp              = HMsApUp;
        hook_MsSetRamChr         = doomMonsters;
        hook_ChangeSphereGrid    = SphereGridChange.change_sphere_grid;
        hook_ChangeNode          = changeGridNode;
        hook_CalcCharacterStats  = calcCharStats;
        hook_BattleStart         = battleStarted;
        hook_BattleEnd           = battleEnded;
        hook_MsSetSaveParam      = h_MsSetSaveParam;
        hook_MsCalcDamageCommand = h_MsCalcDamageCommand;
        hook_SpendSphereLevels   = h_SpendSphereLevels;
        hook_AbmapUseItem        = h_AbmapUseItem;
        hook_AbmapUseSphere      = h_AbmapUseSphere;
        hook_AbmapCanUseSphere   = h_AbmapCanUseSphere;
        hook_MsSaveItemUse       = h_MsSaveItemUse;
        hook_MsGetCommandMP      = h_MsGetCommandMP;
        hook_SensorActive        = h_SensorActive;
        hook_ElementalDamage     = h_ElementalDamage;
        hook_MsBattleEncountExe  = h_MsBattleEncountExe;
    }

    private bool applyHooks()
    {
        return FhCall.MsApUp.hook(this, hook_MsApUp)
            && MsSetRamChr.hook(this, hook_MsSetRamChr)
            && ChangeSphereGrid.hook(this, hook_ChangeSphereGrid)
            && ChangeNode.hook(this, hook_ChangeNode)
            && FhCall.eiAbmParaGet.hook(this, hook_CalcCharacterStats)
            //&& FhCall.MsBattleExe.hook(this, hook_BattleStart)
            && FhCall.FUN_003917d0.hook(this, hook_BattleEnd)
            && FhCall.MsSetSaveParam.hook(this, hook_MsSetSaveParam)
            && MsCalcDamageCommand.hook(this, hook_MsCalcDamageCommand)
            && SpendSphereLevels.hook(this, hook_SpendSphereLevels)
            && AbmapUseItem.hook(this, hook_AbmapUseItem)
            && AbmapUseSphere.hook(this, hook_AbmapUseSphere)
            && AbmapCanUseSphere.hook(this, hook_AbmapCanUseSphere)
            && FhCall.MsSaveItemUse.hook(this, hook_MsSaveItemUse)
            && FhCall.MsGetCommandMP.hook(this, hook_MsGetCommandMP)
            && SensorActive.hook(this, hook_SensorActive)
            && ElementalDamage.hook(this, hook_ElementalDamage)
            && FhCall.MsBattleEncountExe.hook(this, hook_MsBattleEncountExe)
            ;
    }
}
