using System;
using System.Collections.Generic;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;

namespace ffx_doom;

// Agility without breakpoints.
// The game turns Agility into a "tick" (the delay of a rank 1 action) with a table, ctb_base.bin, whose value only
// changes at certain Agility values: 98 and 169 give the same tick. Here the same table is read as a line through
// those values: at each of them the tick is the game's own, between two of them it moves evenly towards the next.
// The table ends at Agility 170, tick 3. The line goes on the way the table was going, each step twice as wide as
// the one before: towards tick 2 at Agility 314.
// A turn counter of the game holds whole ticks. What rounding leaves out of a fighter's delay is kept and added
// to their next one, so over a few turns the delay is the exact one and every point of Agility counts.
// The first turn of a battle and the Delay skills still read the game's table.
// Haste and Slow change a delay by 1.5 instead of the game's 2, everywhere: every action, the turn list's preview and
// the first turn of a battle.
public unsafe partial class MyModule
{
    private const nint CtbTable   = 0xD2A94C; // ctb_base.bin: CtbBase, one entry per Agility 1..255 (same kind of pointer as ItemTable, gridreset.cs)
    private const int  MaxAgility = 255;
    private const int  MaxDelay   = 255;      // a turn counter is one byte

    // Haste divides a delay by this, Slow multiplies it (the game: 2 and 2). The user's numbers, 2026-12-04.
    private const float HasteDelayDivisor   = 1.5f;
    private const float SlowDelayMultiplier = 1.5f;

    // The tick for each Agility 0..255, built from the game's table the first time a delay is asked.
    private static float[]? ctbCurve;

    // What rounding has left out of each fighter's delays so far, in ticks: between -0.5 and 0.5.
    private static readonly Dictionary<nint, float> ctbRemainder = new();

    // More than 0 while the game gives fighters the delay they will really wait (h_TurnEnd, h_OthersDelay).
    // Every other delay it asks for is one to show or to predict: the turn list, the target window, Threaten.
    private static int ctbAssigning;

    private static float[]? buildCtbCurve()
    {
        ExcelHeader* header = excelHeader(CtbTable);
        if (header == null || header->element_size != sizeof(CtbBase)) return null;
        CtbBase* entries = (CtbBase*)(excelTable(CtbTable) + header->data_start);

        // The Agility values where the game's tick changes, each with its tick. Agility a reads entry a - 1, as in the game.
        List<(int agility, int tick)> points = [];
        for (int agility = 1; agility <= header->length; agility++)
        {
            int tick = entries[agility - 1].tick_speed;
            if (points.Count == 0 || tick != points[^1].tick) points.Add((agility, tick));
        }
        if (points.Count < 2) return null;

        // Past the end of the table: one more point, a step twice as wide as the last whole one and one tick lower.
        (int last_agility, int last_tick) = points[^1];
        points.Add((last_agility + 2 * (last_agility - points[^2].agility), last_tick - 1));

        float[] curve = new float[MaxAgility + 1];
        int     from  = 0;
        for (int agility = 1; agility <= MaxAgility; agility++)
        {
            while (from + 2 < points.Count && agility >= points[from + 1].agility) from++;
            (int a0, int t0) = points[from];
            (int a1, int t1) = points[from + 1];
            curve[agility] = t0 + (t1 - t0) * (float)(agility - a0) / (a1 - a0);
        }
        curve[0] = curve[1]; // the game counts Agility 0 as 1

        logger.Info($"Agility curve built from {points.Count - 1} values of the game's table: tick at Agility 97 {curve[97]:F2}, 98 {curve[98]:F2}, 134 {curve[134]:F2}, 169 {curve[169]:F2}, 170 {curve[170]:F2}, 255 {curve[255]:F2}");
        return curve;
    }

    private static float hasteSlowDelay(float delay, int haste_turns, int slow_turns)
    {
        if (haste_turns != 0) delay /= HasteDelayDivisor;
        if (slow_turns  != 0) delay *= SlowDelayMultiplier;
        return delay;
    }

    // The delay of an action for a fighter. The game: tick x rank, halved while Haste lasts (rounded down), doubled
    // while Slow lasts, limited to one byte. Here the tick of the line above, the mod's Haste and Slow and one
    // rounding at the end.
    public int h_ActionDelay(Chr* chr, int rank, int haste_turns, int slow_turns)
    {
        ctbCurve ??= buildCtbCurve();
        if (ctbCurve == null) return ActionDelay.chain_from(h_ActionDelay).fnptr!(chr, rank, haste_turns, slow_turns);

        float exact = hasteSlowDelay(ctbCurve[chr->ram.agility] * Math.Max(rank, 1), haste_turns, slow_turns);

        float owed  = exact + ctbRemainder.GetValueOrDefault((nint)chr);
        int   delay = Math.Clamp((int)MathF.Floor(owed + 0.5f), 0, MaxDelay);
        if (ctbAssigning > 0) ctbRemainder[(nint)chr] = delay == MaxDelay ? 0 : owed - delay;
        return delay;
    }

    // Haste and Slow on a delay the game works out itself: the first turn of a battle, and the delay of an action when
    // h_ActionDelay falls back to the game's. Rounded to the nearest, 0..255.
    public int h_HasteSlowDelay(Chr* chr, int delay, int haste_turns, int slow_turns)
    {
        return Math.Clamp((int)MathF.Floor(hasteSlowDelay(delay, haste_turns, slow_turns) + 0.5f), 0, MaxDelay);
    }

    // The end of a fighter's turn: the game takes the turn off its list and adds the delay of the action to the
    // fighter's counter. The functions it calls around that never ask for a delay (checked on the game's call
    // graph), so the one asked in here is the real one.
    public int h_TurnEnd(int chr_id, int cue_idx, int arg3, int arg4)
    {
        ctbAssigning++;
        int result = TurnEnd.chain_from(h_TurnEnd).fnptr!(chr_id, cue_idx, arg3, arg4);
        ctbAssigning--;
        return result;
    }

    // The game sets one fighter's counter to 0 and gives the others in the party the delay of that fighter's action.
    // It calls nothing else that asks for a delay.
    public void h_OthersDelay(int chr_id, Chr* chr)
    {
        ctbAssigning++;
        OthersDelay.chain_from(h_OthersDelay).fnptr!(chr_id, chr);
        ctbAssigning--;
    }
}
