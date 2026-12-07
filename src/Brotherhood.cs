using System.Collections.Generic;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;

namespace ffx_doom;

// Tidus's Brotherhood grows with the story (the user's design, 2026-12-07). It starts with Strength +1 (weapon.bin,
// made by make_ability_files.py) and takes its next stage when a main story boss dies; the last stage comes with
// Sin's head, fought from the airship. It gains an element at a time and, at the fourth, Tetrastrike in their place.
//  - The piece has five slots from the start: the game's four and the 5th slot (GearFifthSlot.cs). A stage is the
//    whole list of its abilities, in order; the slots after them are empty. The game does not let the player
//    customize Brotherhood (FFX.exe 0x4D5750 refuses a piece with its flag), so an empty slot stays empty.
//  - Nothing is kept in the save. The piece says which stage it is at: its abilities are those of one stage.
//  - A piece found below the stage it was seen at has been rewritten by the game, which upgrades Brotherhood on its own
//    after the Farplane (how it does it was not found in the game's code): it is put back (keepBrotherhood, every frame).
//  - A Brotherhood that was never at a stage (a save from before this) is left alone until the next of the bosses dies.
//  - Some stages use the mod's own abilities: with the game in a language without them (abilityLoaded) nothing here
//    runs, and Brotherhood stays as weapon.bin and the game make it.
public unsafe partial class MyModule
{
    private static readonly ushort[][] BrotherhoodStages =
    [
        [AutoAbilityIds.STRENGTH_3],                                                                                            // Strength +1
        [AutoAbilityIds.STRENGTH_3,     AutoAbilityIds.SENSOR],
        [AutoAbilityIds.STRENGTH_5,     AutoAbilityIds.SENSOR],                                                                 // Strength +2
        [AutoAbilityIds.STRENGTH_5,     AutoAbilityIds.SENSOR, AutoAbilityIds.WATERSTRIKE],
        [AutoAbilityIds.STRENGTH_10,    AutoAbilityIds.SENSOR, AutoAbilityIds.WATERSTRIKE, AutoAbilityIds.ICESTRIKE],           // Strength +3
        [AutoAbilityIds.STRENGTH_10,    AutoAbilityIds.SENSOR, AutoAbilityIds.WATERSTRIKE, AutoAbilityIds.ICESTRIKE, AutoAbilityIds.LIGHTNINGSTRIKE],
        [AutoAbilityIds.STRENGTH_20,    AutoAbilityIds.SENSOR, ModAbilityIds.TETRASTRIKE],                                      // Strength +4
        [AutoAbilityIds.STRENGTH_20,    AutoAbilityIds.SENSOR, ModAbilityIds.TETRASTRIKE,  ModAbilityIds.AGILITY_10],
        [AutoAbilityIds.STRENGTH_20,    AutoAbilityIds.SENSOR, ModAbilityIds.TETRASTRIKE,  ModAbilityIds.AGILITY_10, AutoAbilityIds.FIRST_STRIKE],
        [ModAbilityIds.STRENGTH_FLAT_5, ModAbilityIds.DRAIN,   ModAbilityIds.TETRASTRIKE,  ModAbilityIds.AGILITY_25, AutoAbilityIds.FIRST_STRIKE],
    ];

    // The boss whose death brings each stage: (zone of the battle, monster file) -> stage. Stage 0 is the piece as
    // Wakka gives it. A stage is never taken away: an older save that kills a later boss jumps straight to its stage.
    private static readonly Dictionary<(Areas zone, int file), int> BrotherhoodBosses = new()
    {
        [(Areas.ShipLiki,        114)] = 1, // Sinspawn Echuilles
        [(Areas.Kilika,          102)] = 2, // Sinspawn Geneaux
        [(Areas.MushroomRock,    117)] = 3, // Sinspawn Gui (either battle)
        [(Areas.MacalaniaTemple, 124)] = 4, // Seymour
        [(Areas.Airship,         119)] = 5, // Evrae
        [(Areas.Bevelle,         126)] = 6, // Seymour Natus
        [(Areas.MtGagazet,       142)] = 7, // Seymour Flux
        [(Areas.ZanarkandDome,   130)] = 8, // Yunalesca
        [(Areas.SinBattle,       140)] = 9, // Sin's head
    };

    private const int GearInventorySize  = 200; // SaveData.equipment
    private const int NoBrotherhoodStage = -1;

    // The stage Brotherhood was last seen at, to put it back when the game rewrites it. Not known after a load or in a
    // new game until the piece shows it.
    private int _brotherhoodStage = NoBrotherhoodStage;

    private static bool brotherhoodAvailable() =>
        abilityLoaded(ModAbilityIds.TETRASTRIKE) && abilityLoaded(ModAbilityIds.AGILITY_25) && abilityLoaded(ModAbilityIds.DRAIN);

    // The piece of the gear inventory the game marks as Brotherhood, from `from` on; null when there is none.
    private static Equipment* nextBrotherhood(ref int from)
    {
        if (Globals.save_data == null) return null;
        Equipment* inventory = (Equipment*)&Globals.save_data->equipment;
        for (; from < GearInventorySize; from++)
        {
            Equipment* piece = inventory + from;
            if (piece->exists && piece->is_brotherhood && piece->is_weapon)
            {
                from++;
                return piece;
            }
        }
        return null;
    }

    // What a stage has in a slot 0..4: its ability, or nothing after its last one.
    private static ushort brotherhoodAbility(int stage, int slot) =>
        slot < BrotherhoodStages[stage].Length ? BrotherhoodStages[stage][slot] : NoAbility;

    // The stage whose abilities the piece has, slot by slot; NoBrotherhoodStage when it is at none. A piece as the
    // game hands it out has four slots and no 5th yet: its 5th slot counts as empty, and keepBrotherhood opens it.
    private static int brotherhoodStage(Equipment* piece)
    {
        if (piece->slot_count != GearMaxSlots) return NoBrotherhoodStage;
        ushort fifth = piece->__0x7 == FifthSlotNone ? NoAbility : fifthAbility(piece);

        for (int stage = BrotherhoodStages.Length - 1; stage >= 0; stage--)
        {
            bool same = fifth == brotherhoodAbility(stage, GearMaxSlots);
            for (int slot = 0; slot < GearMaxSlots && same; slot++) same = piece->abilities[slot] == brotherhoodAbility(stage, slot);
            if (same) return stage;
        }
        return NoBrotherhoodStage;
    }

    private static void setBrotherhoodStage(Equipment* piece, int stage)
    {
        piece->slot_count = GearMaxSlots;
        for (int slot = 0; slot < GearMaxSlots; slot++) piece->abilities[slot] = brotherhoodAbility(stage, slot);
        setFifthAbility(piece, brotherhoodAbility(stage, GearMaxSlots));
    }

    // Tidus's stats are worked out again, as the game does when it changes someone's gear: the piece changed in place.
    private void refreshBrotherhoodOwner() => h_MsSetSaveParam((uint)PlySaveId.PC_TIDUS);

    // From h_SpoilsRoll: a monster has just died. One of the bosses brings Brotherhood to its stage, wherever the piece
    // is in the inventory; a piece already at that stage or beyond stays as it is.
    private void brotherhoodBossDefeated(Chr* mon)
    {
        if (mon == null || !brotherhoodAvailable()) return;
        if (!BrotherhoodBosses.TryGetValue((getArea(getFieldName()), monsterFile(mon)), out int stage)) return;

        int from = 0;
        for (Equipment* piece = nextBrotherhood(ref from); piece != null; piece = nextBrotherhood(ref from))
        {
            int before = brotherhoodStage(piece);
            if (before >= stage) continue;

            setBrotherhoodStage(piece, stage);
            _brotherhoodStage = stage;
            refreshBrotherhoodOwner();
            logger.Info($"Brotherhood: stage {before} -> {stage} after m{monsterFile(mon):D3}");
        }
    }

    // Every frame (post_update): remembers the stage of the piece, opens its 5th slot if the game handed it out
    // without, and puts back a piece the game has rewritten or handed out again (below the stage it was seen at: no
    // stage, or an earlier one). The stage seen is forgotten at every load and new game (forgetBrotherhoodStage), so
    // another save's piece is never judged by this one's.
    private void keepBrotherhood()
    {
        if (!brotherhoodAvailable()) return;

        int from = 0;
        for (Equipment* piece = nextBrotherhood(ref from); piece != null; piece = nextBrotherhood(ref from))
        {
            int stage = brotherhoodStage(piece);
            if (stage >= _brotherhoodStage)
            {
                _brotherhoodStage = stage;
                if (stage != NoBrotherhoodStage && piece->__0x7 == FifthSlotNone) piece->__0x7 = FifthSlotEmpty;
                continue;
            }

            setBrotherhoodStage(piece, _brotherhoodStage);
            refreshBrotherhoodOwner();
            logger.Info($"Brotherhood: found at stage {stage}, put back at stage {_brotherhoodStage}");
        }
    }

    // A save has been loaded or a new game started: its Brotherhood has not been seen yet.
    private void forgetBrotherhoodStage() => _brotherhoodStage = NoBrotherhoodStage;
}
