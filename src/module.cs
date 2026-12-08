using System.Runtime.Versioning;
using Fahrenheit;
using Fahrenheit.FFX;

// The mod only ever runs inside the game's Windows process. Fahrenheit marks its Windows-only helpers with the same version.
[assembly: SupportedOSPlatform("windows5.1.2600")]

namespace ffx_doom;

[FhLoad(FhGameId.FFX)]
public unsafe partial class MyModule : FhModule
{
    // FhModule's logger (fahrenheit\logs\<session>\ffx_doom.MyModule.log), shared with the static helpers such as SphereGridChange.
    internal static FhLogger logger = null!;

    // Fahrenheit builds the module itself: one public parameterless constructor, no game calls in it.
    public MyModule()
    {
        logger = _logger;
    }

    // Hooks and event subscriptions are only allowed here.
    public override bool init(FhModContext mod_context, FileStream global_state_file)
    {
        loadSettings(mod_context.Paths.ModDir); // Settings.cs: first, the patches below read the options
        SphereGridChange.load(mod_context.Paths.ResourcesDir);
        FhApi.Events.Common.GameLoop.PostUpdate.subscribe(post_update);
        FhApi.Events.Common.GameLoop.PostLoadGame.subscribe(onGameLoaded);
        breakHpMpLimits();
        checkGearTables();
        if (!applyHooks()) return false;
        patchFifthSlot(); // after the hooks: see GearFifthSlot.cs
        patchJapaneseVoices();
        patchBattleMenuSpeed();
        patchGridMoveCost();
        return true;
    }
}
