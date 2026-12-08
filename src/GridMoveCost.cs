using Fahrenheit;
using Windows.Win32.System.Memory;

namespace ffx_doom;

// Moving on the Sphere Grid along paths the character has already opened costs no sphere levels (the user, 2026-12-08).
// How the game prices a move (FFX.exe, read 2026-12-08):
//  - a path search (0x647560, from the character's node, link by link; set up by 0x6474D0(node, levels, chr)) gives
//    each node the lowest sum of weights to reach it: 1 for a link the character has already opened (its bit in the
//    link's activated_by), 4 for the others; it stops past levels x 4;
//  - a move costs (weight + 3) / 4 levels (0x644F1D), so 4 opened links cost 1 level;
//  - the nodes it reached are marked as targets when their weight is at most levels x 4 (0x65B852); the grid shows
//    levels - cost for the node under the cursor (0x64FD09);
//  - the path walked is rebuilt from the target back, always to the neighbour with the lowest weight (0x656E00).
// Here an opened link weighs 1 and a new one 128: a move costs weight / 128 levels, the number of new links, as long as
// it crosses fewer than 128 opened ones; the search goes as far as levels x 128 + 124, so opened links never use up
// the levels; every node the search reached is a target. Weights stay above 0: with 0 the walk back went round
// between two neighbours of the same weight forever (the game froze, 2026-12-08).
// The grid's menu turns Move off when the character has no levels left (0x65ACA0, entry 0): that would keep a
// character at 0 levels off the free paths, so Move is always on; with 0 levels it reaches only the opened paths.
public unsafe partial class MyModule
{
    private const int GridNewLinkWeight = 128; // a link to open; an opened one weighs 1

    // (place, the game's bytes, the mod's bytes)
    private static readonly (nint at, byte[] game, byte[] mod)[] GridMoveCode =
    [
        // "and eax, -3; add eax, 4" after "neg; sbb" (-1 for an opened link, else 0): 1 or 4.
        // "and eax, -127; sub eax, -128": 1 or 128.
        (0x6475E1, [0x83, 0xE0, 0xFD, 0x83, 0xC0, 0x04], [0x83, 0xE0, 0x81, 0x83, 0xE8, 0x80]),
        // The cost: "add eax, 3; sar eax, 2". "add eax, 0; sar eax, 7": weight / 128.
        (0x644F2F, [0x83, 0xC0, 0x03, 0xC1, 0xF8, 0x02], [0x83, 0xC0, 0x00, 0xC1, 0xF8, 0x07]),
        // The targets: a node is one unless its weight is above "shl edx, 2" (levels x 4): "cmp [weight], dx; ja" past
        // the mark. "or edx, -1" and "jae": unless its weight is 0xFFFF, the mark of a node the search did not reach (it
        // only writes weights up to its limit). Not "or edx, -2": it keeps bit 0 of the levels, so with an odd number
        // of levels the limit was 0xFFFF and every node of the grid was a target (2026-12-08, with 1 level).
        (0x65B852, [0xC1, 0xE2, 0x02], [0x83, 0xCA, 0xFF]),
        (0x65B86B, [0x77], [0x73]),
    ];

    // The grid menu's Move entry: "call" (E8 rel32) of the function giving the character's levels (0x3853E0), then
    // "test eax, eax", and Move is turned off when it gave 0. Instead "mov eax, 1" (B8 01 00 00 00), the same size.
    private const nint MoveMenuLevelsCall = 0x65ACEB;
    private const nint CharacterLevelsAt  = 0x3853E0;

    // A place that is not the game's own code means another FFX.exe: nothing is changed then.
    private void patchGridMoveCost()
    {
        foreach ((nint at, byte[] game, _) in GridMoveCode)
            for (int i = 0; i < game.Length; i++)
                if (FhUtil.get_at<byte>(at + i) != game[i])
                {
                    logger.Error($"Sphere Grid moves: FFX.exe+0x{at:X} is not the game's code, nothing changed");
                    return;
                }
        if (FhUtil.get_at<byte>(MoveMenuLevelsCall) != 0xE8 ||
            FhUtil.get_at<int>(MoveMenuLevelsCall + 1) != (int)(CharacterLevelsAt - (MoveMenuLevelsCall + 5)))
        {
            logger.Error($"Sphere Grid moves: FFX.exe+0x{MoveMenuLevelsCall:X} is not the levels check of Move, nothing changed");
            return;
        }
        if (!GridMoveSearch.hook(this, h_GridMoveSearch))
        {
            logger.Error("Sphere Grid moves: the path search could not be hooked, nothing changed");
            return;
        }

        foreach ((nint at, _, byte[] mod) in GridMoveCode)
        {
            long* code = FhUtil.ptr_at<long>(at); // 8 bytes: the ones changed and the ones after, left as they are
            using (new FhVirtualProtectScope<long>(code, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE))
                for (int i = 0; i < mod.Length; i++) ((byte*)code)[i] = mod[i];
        }
        long* call = FhUtil.ptr_at<long>(MoveMenuLevelsCall);
        using (new FhVirtualProtectScope<long>(call, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE))
        {
            byte* code = (byte*)call;
            code[0] = 0xB8;
            *(int*)(code + 1) = 1;
        }
        logger.Info("Sphere Grid moves: paths already opened cost no levels; Move is on even with 0 levels");
    }

    // The search goes as far as the levels it gets x 4: levels x 32 + 31 make that levels x 128 + 124.
    private void h_GridMoveSearch(int start_node, int levels, int chr_id)
    {
        int scaled = (levels & 0xFFFF) * (GridNewLinkWeight / 4) + (GridNewLinkWeight / 4 - 1);
        GridMoveSearch.chain_from(h_GridMoveSearch).fnptr!(start_node, scaled, chr_id);
    }
}
