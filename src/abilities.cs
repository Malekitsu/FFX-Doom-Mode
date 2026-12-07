using System.Collections.Generic;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using Windows.Win32.System.Memory;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// Changes to the auto-abilities of weapons and armor.
//  - Evade & Counter and Triple Overdrive are out of the game: gear that already has one (found, dropped, celestial)
//    reads and works as Counterattack and Double Overdrive.
//  - Strength, Magic, Defense and Magic Def +x% add points to the stat, not a percent to the damage: Strength +1 to +4,
//    Magic +2 to +8, Defense and Magic Def +4 to +16.
//  - One MP Cost takes 75% off the MP cost instead of making it 1.
//  - Sensor works for everyone while anyone in the party has it, reserves included.
//  - No Encounters only works where someone in the party has reached the area's level.
//  - Elemental Ward, Proof and Eater take 40%, 60% and 75% off the damage of the seven characters.
//  - Every character has Break HP Limit and Break MP Limit.
//  - Capture, Auto-Med, Auto-Phoenix, Ribbon, the four Distill, Overdrive -> AP, Double AP and Triple AP are on
//    no gear and no recipe gives them (their recipes ask for a Master Sphere).
//  - SOS NulTide, NulFrost, NulShock and NulBlaze give their Nul at the start of every battle, not at low HP.
// Which abilities can be customized is data: the recipes in efl/.../jppc/battle/kernel/kaizou.bin.
// The gear the game hands out and the shops sell is data too: weapon.bin and shop_arms.bin in the same folder.
// The new names and descriptions are in efl/.../new_*/battle/kernel/a_ability.bin, one file per language.
public unsafe partial class MyModule
{
    private const nint AbilityTable  = 0xD2A944; // a_ability.bin: AutoAbility (same kind of pointer as ItemTable, gridreset.cs)
    private const int  AbilityIdBase = 0x8000;
    private const ushort NoAbility   = 0x00FF;  // an empty ability slot

    // A removed ability -> the ability it becomes on any gear that has it.
    private static readonly Dictionary<ushort, ushort> AbilityFallbacks = new()
    {
        [AutoAbilityIds.EVADE_N_COUNTER]  = AutoAbilityIds.COUNTERATTACK,
        [AutoAbilityIds.TRIPLE_OVERDRIVE] = AutoAbilityIds.DOUBLE_OVERDRIVE,
        // All Stats stops at +4 (the user, 2026-12-07): +5 and +6 no longer drop (GearDrops.cs) and a piece that has one
        // has +4. Their rows stay in the file: the ids after them must not move.
        [ModAbilityIds.ALL_STATS_FLAT_5]  = ModAbilityIds.ALL_STATS_FLAT_4,
        [ModAbilityIds.ALL_STATS_FLAT_6]  = ModAbilityIds.ALL_STATS_FLAT_4,
    };

    // Abilities no gear has. Here for what monsters drop (filterGearLoot); the gear tables weapon.bin and
    // shop_arms.bin are data files made without them, by the same list in make_ability_files.py.
    private static readonly HashSet<ushort> RemovedAbilities =
    [
        AutoAbilityIds.CAPTURE, AutoAbilityIds.AUTO_MED, AutoAbilityIds.AUTO_PHOENIX, AutoAbilityIds.RIBBON,
        AutoAbilityIds.DISTILL_POWER, AutoAbilityIds.DISTILL_MANA, AutoAbilityIds.DISTILL_SPEED, AutoAbilityIds.DISTILL_ABILITY,
        AutoAbilityIds.OVERDRIVE_TO_AP, AutoAbilityIds.DOUBLE_AP, AutoAbilityIds.TRIPLE_AP,
    ];

    // The game's SOS NulTide, NulFrost, NulShock and NulBlaze (the user's change, 2026-12-04): their Nul no longer comes
    // at low HP (the SOS status is taken out of their entries, changeAutoAbilities); the character has it from the start
    // of every battle instead (h_BattleFirstTurns). Names and descriptions: a_ability.bin, make_ability_files.py.
    private static readonly ushort[] StartNulAbilities =
        [AutoAbilityIds.SOS_NULTIDE, AutoAbilityIds.SOS_NULFROST, AutoAbilityIds.SOS_NULSHOCK, AutoAbilityIds.SOS_NULBLAZE];

    private const byte NulCharges = 1; // what the Nul spells give (command.bin: the hit it takes away)

    // Strength, Magic, Defense and Magic Def +x%: the points each one adds to the stat, in place of the game's percent
    // on the damage dealt or received (the user's numbers, 2026-12-07). The ids keep the game's names: STRENGTH_3 is
    // Strength +1, STRENGTH_20 is Strength +4. The fifth, strongest one of each stat is a row of the mod, with its
    // number in its row (ModAbilityIds.*_FLAT_*). Which stat each one raises: ModAbilityEffects (NewAbilities.cs).
    // The texts show the same numbers: FLAT_STATS in make_ability_files.py.
    private static readonly Dictionary<ushort, byte> AbilityFlatPoints = new()
    {
        [AutoAbilityIds.STRENGTH_3]  = 1, [AutoAbilityIds.MAGIC_3]  = 2, [AutoAbilityIds.DEFENSE_3]  = 4,  [AutoAbilityIds.MAGIC_DEF_3]  = 4,
        [AutoAbilityIds.STRENGTH_5]  = 2, [AutoAbilityIds.MAGIC_5]  = 4, [AutoAbilityIds.DEFENSE_5]  = 8,  [AutoAbilityIds.MAGIC_DEF_5]  = 8,
        [AutoAbilityIds.STRENGTH_10] = 3, [AutoAbilityIds.MAGIC_10] = 6, [AutoAbilityIds.DEFENSE_10] = 12, [AutoAbilityIds.MAGIC_DEF_10] = 12,
        [AutoAbilityIds.STRENGTH_20] = 4, [AutoAbilityIds.MAGIC_20] = 8, [AutoAbilityIds.DEFENSE_20] = 16, [AutoAbilityIds.MAGIC_DEF_20] = 16,
    };

    // One MP Cost: the MP cost is divided by this.
    private const int OneMpCostDivisor = 4;

    // What an elemental defence on the armor takes off the damage of the seven characters, in percent.
    // The game's own three outcomes are half damage (Ward), no damage (Proof) and damage turned into HP (Eater).
    private const int WardReduction  = 40;
    private const int ProofReduction = 60;
    private const int EaterReduction = 75;

    // The game's switch for random encounters: 1 while they can happen. The game clears it when someone in the
    // party has No Encounters on their gear (MsSetSaveParam) and reads it when it rolls for an encounter.
    private const nint EncountersAllowed = 0xD2A9D7;

    // Constants in the game's code. It picks a character's HP limit (9,999 or 99,999) and MP limit (999 or 9,999)
    // from Break HP Limit and Break MP Limit in two functions, each time as "low limit + (has the ability ? extra : 0)".
    // The extra becomes 0 and the low limit becomes the high one, so the ability no longer matters.
    private static readonly (nint offset, int game_value, int value)[] LimitConstants =
    [
        (0x3867D3, 0x15F90, 0), (0x3867D8, 9999, 99999), // MsSetSaveParam (stats outside battle): HP
        (0x3867FB, 0x2328,  0), (0x386800, 999,  9999),  // MsSetSaveParam: MP
        (0x38D2CA, 0x15F90, 0), (0x38D2CF, 9999, 99999), // MsLimitStatusProcess (in battle): HP
        (0x38D33E, 0x2328,  0), (0x38D343, 999,  9999),  // MsLimitStatusProcess: MP
    ];

    private static AutoAbility* autoAbility(ushort ability) => excelEntry<AutoAbility>(AbilityTable, ability - AbilityIdBase);

    // Whether the loaded table holds this ability. For an id it does not hold, the game's getter gives the table's
    // first entry: the mod's new abilities (NewAbilities.cs) are only in the languages whose file the mod ships.
    private static bool abilityLoaded(ushort ability)
    {
        ExcelHeader* header = excelHeader(AbilityTable);
        int          idx    = ability - AbilityIdBase;
        return header != null && header->element_size == sizeof(AutoAbility) && idx >= header->index_first && idx <= header->index_last;
    }

    // Written in the table the game has loaded, so it holds for every language and for gear from any source.
    // A removed ability gets the whole entry of its fallback: name, description, effect and customization group.
    // Called every frame because the game can load its tables again, and before the game works out a character's
    // stats (h_MsSetSaveParam), which is where it adds up the +x% of the equipped gear (none any more for Strength,
    // Magic, Defense and Magic Def: their percent flags are cleared here).
    private static void changeAutoAbilities()
    {
        ExcelHeader* header = excelHeader(AbilityTable);
        if (header == null || sizeof(AutoAbility) != header->element_size) return;

        foreach ((ushort removed, ushort fallback) in AbilityFallbacks)
            if (abilityLoaded(removed) && abilityLoaded(fallback)) *autoAbility(removed) = *autoAbility(fallback);
        foreach ((ushort ability, byte points) in AbilityFlatPoints)
        {
            AutoAbility* row = autoAbility(ability);
            row->stat_inc_amount = points;
            row->stat_inc_flags  = StatIncreaseFlags.NONE; // no percent from the game: the mod adds the points (addFlatStats)
        }
        foreach (ushort ability in StartNulAbilities)                   autoAbility(ability)->status_auto_temporal = 0;
    }

    // The start of a battle: once the game has set every fighter's first turn, each of the seven characters with one of
    // StartNulAbilities on their weapon or armor has that Nul, one charge as the spell gives, unless KO'd.
    public void h_BattleFirstTurns(int mode)
    {
        BattleFirstTurns.chain_from(h_BattleFirstTurns).fnptr!(mode);
        if (PlaytestLog) logPartySnapshot(); // PlaytestLog.cs
        if (Globals.Battle.player_characters == null) return;

        for (int chr_id = 0; chr_id < GridCharacters; chr_id++)
        {
            Chr* chr = Globals.Battle.player_characters + chr_id;
            if (chr->ram.hp <= 0) continue;
            foreach (ushort ability in StartNulAbilities)
            {
                if (!hasEquipped(chr_id, ability)) continue;
                byte* charges = nulCharges(chr, ability);
                if (*charges == 0) *charges = NulCharges;
            }
        }
    }

    private static byte* nulCharges(Chr* chr, ushort ability) => ability switch
    {
        AutoAbilityIds.SOS_NULTIDE  => &chr->ram.status_suffer_turns_left.nul_tide,
        AutoAbilityIds.SOS_NULFROST => &chr->ram.status_suffer_turns_left.nul_frost,
        AutoAbilityIds.SOS_NULSHOCK => &chr->ram.status_suffer_turns_left.nul_shock,
        _                           => &chr->ram.status_suffer_turns_left.nul_blaze,
    };

    // Break HP Limit and Break MP Limit for everyone: see LimitConstants. Done once, when the mod starts.
    // A constant that is not the game's own means another FFX.exe: nothing is changed then.
    private static void breakHpMpLimits()
    {
        foreach ((nint offset, int game_value, int _) in LimitConstants)
        {
            if (FhUtil.get_at<int>(offset) == game_value) continue;
            logger.Error($"Break HP/MP Limit not applied: FFX.exe+0x{offset:X} is not {game_value}");
            return;
        }

        foreach ((nint offset, int _, int value) in LimitConstants)
        {
            int* constant = FhUtil.ptr_at<int>(offset);
            using (new FhVirtualProtectScope<int>(constant, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE)) *constant = value;
        }
        logger.Info("Break HP Limit and Break MP Limit apply to everyone");
    }

    // A monster's gear abilities, per character: a weapon list and an armor list of 8, slot 0 an ability the gear
    // always has (0: none), slots 1..7 the ones it can get. A removed ability leaves slot 0 empty; in the other
    // slots another ability of the same list takes its place, because the game has no list with an empty slot there.
    // A list with nothing else (Greater Sphere, Shinryu, Penance) is left as it is.
    private const int GearLootLists    = 14;
    private const int GearLootListSize = 8;

    private static void filterGearLoot(ChrEquipmentLoot* gear)
    {
        ushort* list = (ushort*)&gear->abilities_tidus;
        for (int l = 0; l < GearLootLists; l++, list += GearLootListSize)
        {
            if (RemovedAbilities.Contains(list[0])) list[0] = 0;

            ushort kept = 0;
            for (int slot = 1; slot < GearLootListSize && kept == 0; slot++)
                if (!RemovedAbilities.Contains(list[slot])) kept = list[slot];
            if (kept == 0) continue;

            for (int slot = 1; slot < GearLootListSize; slot++)
                if (RemovedAbilities.Contains(list[slot])) list[slot] = kept;
        }
    }

    // The damage of an attack with elements, after the target's weaknesses and defences.
    // For the seven characters the game's half, none and absorbed become WardReduction, ProofReduction and EaterReduction.
    // Which of them applies (several elements, a weakness first) stays the game's decision: it is asked with a
    // known amount, which changes nothing in the game.
    // Several defences against one element (Fire -40% with Elements -75%) never add up: the game takes the strongest
    // (absorbed, then none, then half: FFX.exe 0x38A360), so only the highest reduction counts (the user's rule, 2026-12-07).
    private const int ElementProbe = 1000;

    public int h_ElementalDamage(Chr* target, Command* command, int elements, int damage)
    {
        int result = ElementalDamage.chain_from(h_ElementalDamage).fnptr!(target, command, elements, damage);

        long chr_id = target - Globals.Battle.player_characters;
        if (elements == 0 || chr_id < 0 || chr_id >= GridCharacters) return result;

        int probe     = ElementalDamage.chain_from(h_ElementalDamage).fnptr!(target, command, elements, ElementProbe);
        int reduction = probe < 0                 ? EaterReduction
                      : probe == 0                ? ProofReduction
                      : probe == ElementProbe / 2 ? WardReduction
                      : 0;
        return reduction == 0 ? result : damage * (100 - reduction) / 100;
    }

    // The game rolls for a random encounter here. No Encounters only works against weaker enemies: someone in
    // the party must have reached the level of the area (areaApValues, the same level that limits AP).
    // Otherwise the game's switch is put back on for the roll.
    public int h_MsBattleEncountExe(int field_id, int group_idx, float walked_delta)
    {
        byte* allowed    = FhUtil.ptr_at<byte>(EncountersAllowed);
        byte  game_value = *allowed;
        if (game_value == 0 && !partyHasAreaLevel(field_id)) *allowed = 1;

        int result = FhCall.MsBattleEncountExe.chain_from(h_MsBattleEncountExe).fnptr!(field_id, group_idx, walked_delta);
        *allowed = game_value;
        return result;
    }

    private bool partyHasAreaLevel(int field_id)
    {
        int field_idx = FhCall.MsBtlListFieldNum.fnptr!(field_id);
        if (field_idx < 0) return true; // not a field with battles: nothing to decide

        BtlBinField* field      = FhCall.MsBtlListField.fnptr!(field_idx);
        int          area_level = areaApValues[getArea(fieldName(&field->name[0]))];

        for (int chr_id = 0; chr_id < GridCharacters; chr_id++)
        {
            PlySave* ply = &Globals.save_data->ply_saves[chr_id];
            if (ply->join && ply->slv_spent + ply->slv_available >= area_level) return true;
        }
        return false;
    }

    // What a command costs a character in battle: the game shows this number and takes it from the MP.
    // With One MP Cost the game returns 1. Here the full cost (already doubled by Magic Booster) is asked without
    // the two discounts and then divided, rounded up like the game rounds Half MP Cost.
    public int h_MsGetCommandMP(int chr_id, Command* command)
    {
        Chr* chr = FhCall.MsGetChr.fnptr!(chr_id);
        if (command == null || chr == null || !chr->ram.auto_ability_effects.has_one_mp_cost)
            return FhCall.MsGetCommandMP.chain_from(h_MsGetCommandMP).fnptr!(chr_id, command);

        bool has_half_mp_cost = chr->ram.auto_ability_effects.has_half_mp_cost;
        chr->ram.auto_ability_effects.has_one_mp_cost  = false;
        chr->ram.auto_ability_effects.has_half_mp_cost = false;
        int full_cost = FhCall.MsGetCommandMP.chain_from(h_MsGetCommandMP).fnptr!(chr_id, command);
        chr->ram.auto_ability_effects.has_one_mp_cost  = true;
        chr->ram.auto_ability_effects.has_half_mp_cost = has_half_mp_cost;

        return (full_cost + OneMpCostDivisor - 1) / OneMpCostDivisor;
    }

    // Whether the battle shows the enemy's data (Sensor): 0 no, -1 yes.
    // The game says yes while a character on the field has Sensor and can act. Here also while anyone who is in
    // the party has it on their gear: PlySave holds the effects of the equipped gear for the reserves too.
    public int h_SensorActive()
    {
        int active = SensorActive.chain_from(h_SensorActive).fnptr!();
        if (active != 0) return active;

        for (int chr_id = 0; chr_id < GridCharacters; chr_id++)
        {
            PlySave* ply = &Globals.save_data->ply_saves[chr_id];
            if (ply->join && ply->auto_ability_effects.has_sensor) return -1;
        }
        return 0;
    }
}
