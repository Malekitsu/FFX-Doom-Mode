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
//  - Strength, Magic, Defense and Magic Def +3%, +5%, +10% give +5%, +10%, +15%; +20% stays.
//  - One MP Cost takes 75% off the MP cost instead of making it 1.
//  - Sensor works for everyone while anyone in the party has it, reserves included.
//  - No Encounters only works where someone in the party has reached the area's level.
//  - Elemental Ward, Proof and Eater take 40%, 60% and 75% off the damage of the seven characters.
//  - Every character has Break HP Limit and Break MP Limit.
//  - Capture, Auto-Med, Auto-Phoenix, Ribbon, the four Distill, Overdrive -> AP, Double AP and Triple AP are on
//    no gear and no recipe gives them (their recipes ask for a Master Sphere).
// Which abilities can be customized is data: the recipes in efl/.../jppc/battle/kernel/kaizou.bin.
// The gear the game hands out and the shops sell is data too: weapon.bin and shop_arms.bin in the same folder.
// The new names and descriptions are in efl/.../new_*/battle/kernel/a_ability.bin, one file per language.
public unsafe partial class MyModule
{
    private const nint AbilityTable  = 0xD2A944; // a_ability.bin: AutoAbility (same kind of pointer as ItemTable, gridreset.cs)
    private const int  AbilityIdBase = 0x8000;

    // A removed ability -> the ability it becomes on any gear that has it.
    private static readonly Dictionary<ushort, ushort> AbilityFallbacks = new()
    {
        [AutoAbilityIds.EVADE_N_COUNTER]  = AutoAbilityIds.COUNTERATTACK,
        [AutoAbilityIds.TRIPLE_OVERDRIVE] = AutoAbilityIds.DOUBLE_OVERDRIVE,
    };

    // Abilities no gear has. Here for what monsters drop (filterGearLoot); the gear tables weapon.bin and
    // shop_arms.bin are data files made without them, by the same list in make_ability_files.py.
    private static readonly HashSet<ushort> RemovedAbilities =
    [
        AutoAbilityIds.CAPTURE, AutoAbilityIds.AUTO_MED, AutoAbilityIds.AUTO_PHOENIX, AutoAbilityIds.RIBBON,
        AutoAbilityIds.DISTILL_POWER, AutoAbilityIds.DISTILL_MANA, AutoAbilityIds.DISTILL_SPEED, AutoAbilityIds.DISTILL_ABILITY,
        AutoAbilityIds.OVERDRIVE_TO_AP, AutoAbilityIds.DOUBLE_AP, AutoAbilityIds.TRIPLE_AP,
    ];

    // Strength, Magic, Defense and Magic Def +x%: the percent each one adds to the damage dealt, or takes off
    // the damage received. The ids keep the game's numbers.
    private static readonly Dictionary<ushort, byte> AbilityPercents = new()
    {
        [AutoAbilityIds.STRENGTH_3]  = 5,  [AutoAbilityIds.MAGIC_3]  = 5,  [AutoAbilityIds.DEFENSE_3]  = 5,  [AutoAbilityIds.MAGIC_DEF_3]  = 5,
        [AutoAbilityIds.STRENGTH_5]  = 10, [AutoAbilityIds.MAGIC_5]  = 10, [AutoAbilityIds.DEFENSE_5]  = 10, [AutoAbilityIds.MAGIC_DEF_5]  = 10,
        [AutoAbilityIds.STRENGTH_10] = 15, [AutoAbilityIds.MAGIC_10] = 15, [AutoAbilityIds.DEFENSE_10] = 15, [AutoAbilityIds.MAGIC_DEF_10] = 15,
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
    // stats (h_MsSetSaveParam), which is where it adds up the +x% of the equipped gear.
    private static void changeAutoAbilities()
    {
        ExcelHeader* header = excelHeader(AbilityTable);
        if (header == null || sizeof(AutoAbility) != header->element_size) return;

        foreach ((ushort removed, ushort fallback) in AbilityFallbacks) *autoAbility(removed) = *autoAbility(fallback);
        foreach ((ushort ability, byte percent) in AbilityPercents)     autoAbility(ability)->stat_inc_amount = percent;
    }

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

    // ---- debug --------------------------------------------------------------------------------------------------

    // Every loaded save gets the gear below, to test the changes above. A piece the inventory already holds
    // (same owner, kind and abilities) is not given again, so loading many times does not fill the inventory.
    // A 5th ability gives the piece a 5th slot (GearFifthSlot.cs); NoAbility there: an empty 5th slot.
    // Only abilities the mod allows. Must be false in a release.
    private const bool DebugGiveGear = true;

    private static readonly (int owner, bool armor, ushort[] abilities)[] DebugGear =
    [
        (PlySaveId.PC_TIDUS,   false, [AutoAbilityIds.STRENGTH_3, AutoAbilityIds.STRENGTH_5, AutoAbilityIds.STRENGTH_10, AutoAbilityIds.STRENGTH_20]),
        (PlySaveId.PC_LULU,    false, [AutoAbilityIds.MAGIC_3, AutoAbilityIds.MAGIC_5, AutoAbilityIds.MAGIC_10, AutoAbilityIds.MAGIC_20]),
        (PlySaveId.PC_LULU,    false, [AutoAbilityIds.ONE_MP_COST, AutoAbilityIds.MAGIC_BOOSTER]),
        (PlySaveId.PC_KIMAHRI, false, [AutoAbilityIds.SENSOR, AutoAbilityIds.COUNTERATTACK]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.DEFENSE_3, AutoAbilityIds.DEFENSE_5, AutoAbilityIds.DEFENSE_10, AutoAbilityIds.DEFENSE_20]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.MAGIC_DEF_3, AutoAbilityIds.MAGIC_DEF_5, AutoAbilityIds.MAGIC_DEF_10, AutoAbilityIds.MAGIC_DEF_20]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.FIRE_WARD]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.FIREPROOF]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.FIRE_EATER]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.NO_ENCOUNTERS]),
        // 5th slot prototype: Strength +20% in the 5th slot only (Status: Strength), Counterattack in the 5th slot only
        // (battle), HP +30% in the 5th slot only (Status: max HP), an empty 5th slot.
        (PlySaveId.PC_TIDUS,   false, [AutoAbilityIds.FIRESTRIKE, AutoAbilityIds.ICESTRIKE, AutoAbilityIds.LIGHTNINGSTRIKE, AutoAbilityIds.WATERSTRIKE, AutoAbilityIds.STRENGTH_20]),
        (PlySaveId.PC_TIDUS,   false, [AutoAbilityIds.PIERCING, NoAbility, NoAbility, NoAbility, AutoAbilityIds.COUNTERATTACK]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.FIRE_WARD, AutoAbilityIds.ICE_WARD, AutoAbilityIds.LIGHTNING_WARD, AutoAbilityIds.WATER_WARD, AutoAbilityIds.HP_30]),
        (PlySaveId.PC_TIDUS,   true,  [AutoAbilityIds.DEFENSE_3, NoAbility, NoAbility, NoAbility, NoAbility]),
        // The mod's own abilities (NewAbilities.cs).
        (PlySaveId.PC_TIDUS,   false, [ModAbilityIds.DRAIN, ModAbilityIds.MAGIC_DRAIN, ModAbilityIds.AGILITY_25, ModAbilityIds.LUCK_15, ModAbilityIds.STRENGTH_25]),
        (PlySaveId.PC_TIDUS,   false, [ModAbilityIds.ALL_STATS_FLAT_6]),
        (PlySaveId.PC_LULU,    false, [ModAbilityIds.BLOOD_MAGIC, ModAbilityIds.MAGIC_25, ModAbilityIds.MAGIC_DRAIN]),
        (PlySaveId.PC_TIDUS,   true,  [ModAbilityIds.DAMAGE_TAKEN_15, ModAbilityIds.MANA_SHIELD, ModAbilityIds.EVASION_40, ModAbilityIds.ACCURACY_25, ModAbilityIds.HP_40]),
        (PlySaveId.PC_TIDUS,   true,  [ModAbilityIds.SOS_NULALL, ModAbilityIds.UNSTOPPABLE, ModAbilityIds.MIND_FORTITUDE, ModAbilityIds.PURITY]),
        (PlySaveId.PC_TIDUS,   true,  [ModAbilityIds.DEFENSE_25, ModAbilityIds.MAGIC_DEF_25, ModAbilityIds.MP_40]),
        (PlySaveId.PC_TIDUS,   false, [ModAbilityIds.TETRASTRIKE]),
        (PlySaveId.PC_TIDUS,   true,  [ModAbilityIds.TETRA_EATER]),
    ];

    // The values every piece in the game's own gear tables (weapon.bin) has, weapons and armor alike.
    private const byte DebugGearFormula = 1, DebugGearPower = 16, DebugGearCrit = 3, DebugGearSlots = 4;
    private const byte GearTypeArmor = 1;      // Equipment.type: 0 weapon, 1 armor
    private const ushort NoAbility = 0x00FF;   // an empty ability slot
    private const int    GearInventorySize = 200;

    private static void debugGiveGear()
    {
        if (sizeof(Equipment) != 0x16) return; // the game's gear entry

        int added = 0;
        foreach ((int owner, bool armor, ushort[] abilities) in DebugGear)
        {
            Equipment gear = default;
            gear.owner        = (byte)owner;
            gear.type         = armor ? GearTypeArmor : (byte)0;
            gear.dmg_formula  = DebugGearFormula;
            gear.power        = DebugGearPower;
            gear.crit_bonus   = DebugGearCrit;
            gear.slot_count   = DebugGearSlots;
            for (int slot = 0; slot < DebugGearSlots; slot++)
                gear.abilities[slot] = slot < abilities.Length ? abilities[slot] : NoAbility;
            if (abilities.Length > DebugGearSlots) setFifthAbility(&gear, abilities[DebugGearSlots]);

            if (inventoryHolds(&gear)) continue;

            FhCall.MsSetWeaponName.fnptr!(&gear);                 // the name and model the game gives such a piece
            if (FhCall.FUN_003ab910.fnptr!(&gear) == 0) break;    // adds it to the first free slot; 0: inventory full
            added++;
        }
        logger.Info($"Debug: {added} pieces of gear added to the inventory");
    }

    private static bool inventoryHolds(Equipment* gear)
    {
        for (int i = 0; i < GearInventorySize; i++)
        {
            Equipment* owned = &Globals.save_data->equipment[i];
            if (!owned->exists || owned->owner != gear->owner || owned->type != gear->type || owned->__0x7 != gear->__0x7) continue;

            bool same = true;
            for (int slot = 0; slot < DebugGearSlots && same; slot++) same = owned->abilities[slot] == gear->abilities[slot];
            if (same) return true;
        }
        return false;
    }
}
