using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// The base stats of the seven characters: the values the game keeps in each character's save (PlySave.base_*).
// The game takes them from ply_save.bin when a new game starts (MsSetSaveStartGame, FFX.exe 0x386B00, which reads the
// file and frees it) and never changes them after: the Sphere Grid nodes are summed apart (eiAbmParaGet, a table at
// SaveData+0x9370) and added on top with the gear by MsSetSaveParam. ply_save.bin has the same numbers in every
// language (only the names differ), so the mod writes its numbers into the save instead of shipping ten files:
// when a new game starts, and to every loaded save, so a save started before a change gets it too.
public unsafe partial class MyModule
{
    private readonly record struct BaseStats(uint HP, uint MP, byte Str, byte Def, byte Mag, byte MDef, byte Agi, byte Luck, byte Eva, byte Acc);

    // In PlySaveId order. The game's value is in the comment where the mod's differs.
    private static readonly BaseStats[] CharacterBaseStats =
    [
        //   HP          MP          Str       Def       Mag       MDef      Agi       Luck      Eva       Acc
        new(HP:  520, MP: 12, Str: 15, Def: 26, Mag:  5, MDef: 20, Agi: 10, Luck: 18, Eva: 10, Acc: 10), // Tidus:   Def 10, MDef 5
        new(HP:  475, MP: 44, Str:  5, Def: 20, Mag: 20, MDef: 26, Agi: 10, Luck: 17, Eva: 30, Acc:  3), // Yuna:    MP 84, Def 5, MDef 20
        new(HP: 1030, MP: 33, Str: 20, Def: 36, Mag:  5, MDef: 18, Agi:  5, Luck: 17, Eva:  5, Acc:  3), // Auron:   Def 15, MDef 5
        new(HP:  744, MP: 38, Str: 18, Def: 28, Mag: 17, MDef: 28, Agi:  6, Luck: 18, Eva:  5, Acc:  5), // Kimahri: HP 644, MP 78, Str 16, Def 15, MDef 5
        new(HP:  618, MP: 10, Str: 14, Def: 24, Mag: 10, MDef: 24, Agi:  7, Luck: 19, Eva:  5, Acc: 25), // Wakka:   Def 10, MDef 5
        new(HP:  380, MP: 52, Str:  5, Def: 12, Mag: 20, MDef: 32, Agi:  5, Luck: 17, Eva: 40, Acc:  3), // Lulu:    MP 92, Def 8, MDef 30
        new(HP:  360, MP: 85, Str: 10, Def: 20, Mag: 10, MDef: 20, Agi: 16, Luck: 18, Eva:  5, Acc:  5), // Rikku:   Def 8, MDef 8
    ];

    // Rikku starts with 12 sphere levels spent instead of the game's 25 (the mod's level is spent + available).
    // Unlike the base stats, the spent levels change in play, so they are set once: in a save the mod's numbers never
    // reached, which still has the game's Defense 8 and 25 levels.
    private const byte RikkuStartLevel = 12, RikkuGameLevel = 25, RikkuGameDefense = 8;

    // A new game: the game has just filled every character's save from ply_save.bin.
    public void h_MsSetSaveStartGame()
    {
        FhCall.MsSetSaveStartGame.chain_from(h_MsSetSaveStartGame).fnptr!();
        forgetBrotherhoodStage(); // Brotherhood.cs
        applyCharacterBaseStats(newGame: true);
    }

    private static void applyCharacterBaseStats(bool newGame)
    {
        for (int chr = 0; chr < CharacterBaseStats.Length; chr++)
        {
            PlySave*  ply = &Globals.save_data->ply_saves[chr];
            BaseStats s   = CharacterBaseStats[chr];

            if (chr == PlySaveId.PC_RIKKU && ply->base_defense == RikkuGameDefense && ply->slv_spent == RikkuGameLevel)
                ply->slv_spent = RikkuStartLevel;

            ply->base_hp            = s.HP;   ply->base_mp            = s.MP;
            ply->base_strength      = s.Str;  ply->base_defense       = s.Def;
            ply->base_magic         = s.Mag;  ply->base_magic_defense = s.MDef;
            ply->base_agility       = s.Agi;  ply->base_luck          = s.Luck;
            ply->base_evasion       = s.Eva;  ply->base_accuracy      = s.Acc;
        }

        // After a load the game works out the final stats itself, right after this event (eiAbmParaGet, which ends with
        // MsSetSaveParamAll), from these bases. Not from here: at PostLoadGame the grid totals are still those of the
        // save loaded before, and MsSetSaveParam adds the totals' abilities to abi_map for good, so the loaded save got
        // the abilities of the one before (found on 2026-12-04). In a new game the game has already rebuilt the totals
        // (eiAbmParaGet runs inside MsSetSaveStartGame).
        if (!newGame) return;

        FhCall.MsSetSaveParamAll.fnptr!(); // the final stats from the new bases, the grid and the gear

        // A new game starts at full HP and MP, as the game's own values do.
        for (int chr = 0; chr < CharacterBaseStats.Length; chr++)
        {
            PlySave* ply = &Globals.save_data->ply_saves[chr];
            ply->hp = ply->max_hp;
            ply->mp = ply->max_mp;
        }
    }
}
