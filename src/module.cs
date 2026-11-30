using Fahrenheit;
using Fahrenheit.FFX;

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
        createHookDelegates();
    }

    // Hooks and event subscriptions are only allowed here.
    public override bool init(FhModContext mod_context, FileStream global_state_file)
    {
        SphereGridChange.load(mod_context.Paths.ResourcesDir);
        FhApi.Events.Common.GameLoop.PostUpdate.subscribe(post_update);
        FhApi.Events.Common.GameLoop.PostLoadGame.subscribe(onGameLoaded);
        return applyHooks();
    }
}
