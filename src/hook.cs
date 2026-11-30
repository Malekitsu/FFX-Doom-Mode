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
            ;
    }
}
