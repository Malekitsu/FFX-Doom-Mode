using System;
using System.Collections.Generic;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// The mod's own auto-abilities (2026-12-03). They are rows after the game's last one in a_ability.bin
// (efl/.../new_*/battle/kernel/, made by make_ability_files.py), ids 0x8086 on; drop only, no recipe.
// Each row has its name, description, its own group (so they all add up, with each other and with the game's)
// and its number in stat_inc_amount, the same number its texts show. Who runs the effect:
//  - the game, from the row's own data: HP and MP +40%, SOS NulAll
//    (the four SOS Nul in one row), Unstoppable, Mind Fortitude and Purity (several status defences in one row),
//    Tetrastrike and Elements -75% (the four elemental Strikes / Eaters in one row; -75% is the mod's Eater, abilities.cs);
//  - the mod, here: flat stats, Drain, Magic Drain, Damage Taken, Mana Shield and Blood Magic (ModAbilityEffects).
//    The flat stats include the game's own Strength, Magic, Defense and Magic Def +x% (their points: abilities.cs).
// The numbers live in the file, next to the texts that show them; here only what each ability does.
// Only the languages whose a_ability.bin the mod ships have the rows (English, Italian, French, German, Spanish);
// in the others the new abilities never drop and do nothing (abilityLoaded).
public unsafe partial class MyModule
{
    private static class ModAbilityIds
    {
        // weapon
        public const ushort DRAIN = 0x8086, MAGIC_DRAIN = 0x8087, STRENGTH_FLAT_5 = 0x8088, MAGIC_FLAT_10 = 0x8089;
        public const ushort AGILITY_5 = 0x808A, AGILITY_10 = 0x808B, AGILITY_15 = 0x808C, AGILITY_20 = 0x808D, AGILITY_25 = 0x808E;
        public const ushort LUCK_3 = 0x808F, LUCK_6 = 0x8090, LUCK_9 = 0x8091, LUCK_12 = 0x8092, LUCK_15 = 0x8093;
        // armor (Accuracy drops on weapons: GearDrops.cs)
        public const ushort HP_40 = 0x8094, MP_40 = 0x8095, DEFENSE_FLAT_20 = 0x8096, MAGIC_DEF_FLAT_20 = 0x8097;
        public const ushort ACCURACY_5 = 0x8098, ACCURACY_10 = 0x8099, ACCURACY_15 = 0x809A, ACCURACY_20 = 0x809B, ACCURACY_25 = 0x809C;
        public const ushort EVASION_8 = 0x809D, EVASION_15 = 0x809E, EVASION_22 = 0x809F, EVASION_30 = 0x80A0, EVASION_40 = 0x80A1;
        // added the same day
        public const ushort DAMAGE_TAKEN_3 = 0x80A2, DAMAGE_TAKEN_6 = 0x80A3, DAMAGE_TAKEN_9 = 0x80A4, DAMAGE_TAKEN_12 = 0x80A5, DAMAGE_TAKEN_15 = 0x80A6;
        public const ushort ALL_STATS_FLAT_1 = 0x80A7, ALL_STATS_FLAT_2 = 0x80A8, ALL_STATS_FLAT_3 = 0x80A9,
                            ALL_STATS_FLAT_4 = 0x80AA, ALL_STATS_FLAT_5 = 0x80AB, ALL_STATS_FLAT_6 = 0x80AC;
        public const ushort SOS_NULALL = 0x80AD, UNSTOPPABLE = 0x80AE, MIND_FORTITUDE = 0x80AF, PURITY = 0x80B0;
        public const ushort MANA_SHIELD = 0x80B1, BLOOD_MAGIC = 0x80B2;
        // 2026-12-04
        public const ushort TETRASTRIKE = 0x80B3, TETRA_EATER = 0x80B4;
    }

    // What the mod does with an ability's number:
    //  Strength..AllStats: points added to the stat (AllStats: to the eight stats, not HP and MP);
    //  Drain, MagicDrain: percent of the physical / magical HP damage dealt, healed;
    //  DamageTaken: percent taken off all HP damage received;
    //  ManaShield: damage one MP absorbs; BloodMagic: HP one MP of cost takes.
    private enum ModEffect { Strength, Magic, Defense, MagicDefense, Agility, Luck, Evasion, Accuracy, AllStats, Drain, MagicDrain, DamageTaken, ManaShield, BloodMagic }

    private static readonly Dictionary<ushort, ModEffect> ModAbilityEffects = new()
    {
        // The game's four of each stat (their points: AbilityFlatPoints, abilities.cs) and the mod's fifth.
        [AutoAbilityIds.STRENGTH_3]  = ModEffect.Strength,     [AutoAbilityIds.STRENGTH_5]  = ModEffect.Strength,     [AutoAbilityIds.STRENGTH_10]  = ModEffect.Strength,
        [AutoAbilityIds.STRENGTH_20] = ModEffect.Strength,     [ModAbilityIds.STRENGTH_FLAT_5]   = ModEffect.Strength,
        [AutoAbilityIds.MAGIC_3]     = ModEffect.Magic,        [AutoAbilityIds.MAGIC_5]     = ModEffect.Magic,        [AutoAbilityIds.MAGIC_10]     = ModEffect.Magic,
        [AutoAbilityIds.MAGIC_20]    = ModEffect.Magic,        [ModAbilityIds.MAGIC_FLAT_10]     = ModEffect.Magic,
        [AutoAbilityIds.DEFENSE_3]   = ModEffect.Defense,      [AutoAbilityIds.DEFENSE_5]   = ModEffect.Defense,      [AutoAbilityIds.DEFENSE_10]   = ModEffect.Defense,
        [AutoAbilityIds.DEFENSE_20]  = ModEffect.Defense,      [ModAbilityIds.DEFENSE_FLAT_20]   = ModEffect.Defense,
        [AutoAbilityIds.MAGIC_DEF_3] = ModEffect.MagicDefense, [AutoAbilityIds.MAGIC_DEF_5] = ModEffect.MagicDefense, [AutoAbilityIds.MAGIC_DEF_10] = ModEffect.MagicDefense,
        [AutoAbilityIds.MAGIC_DEF_20] = ModEffect.MagicDefense, [ModAbilityIds.MAGIC_DEF_FLAT_20] = ModEffect.MagicDefense,
        [ModAbilityIds.DRAIN]       = ModEffect.Drain,
        [ModAbilityIds.MAGIC_DRAIN] = ModEffect.MagicDrain,
        [ModAbilityIds.AGILITY_5]   = ModEffect.Agility,  [ModAbilityIds.AGILITY_10]  = ModEffect.Agility,  [ModAbilityIds.AGILITY_15]  = ModEffect.Agility,
        [ModAbilityIds.AGILITY_20]  = ModEffect.Agility,  [ModAbilityIds.AGILITY_25]  = ModEffect.Agility,
        [ModAbilityIds.LUCK_3]      = ModEffect.Luck,     [ModAbilityIds.LUCK_6]      = ModEffect.Luck,     [ModAbilityIds.LUCK_9]      = ModEffect.Luck,
        [ModAbilityIds.LUCK_12]     = ModEffect.Luck,     [ModAbilityIds.LUCK_15]     = ModEffect.Luck,
        [ModAbilityIds.ACCURACY_5]  = ModEffect.Accuracy, [ModAbilityIds.ACCURACY_10] = ModEffect.Accuracy, [ModAbilityIds.ACCURACY_15] = ModEffect.Accuracy,
        [ModAbilityIds.ACCURACY_20] = ModEffect.Accuracy, [ModAbilityIds.ACCURACY_25] = ModEffect.Accuracy,
        [ModAbilityIds.EVASION_8]   = ModEffect.Evasion,  [ModAbilityIds.EVASION_15]  = ModEffect.Evasion,  [ModAbilityIds.EVASION_22]  = ModEffect.Evasion,
        [ModAbilityIds.EVASION_30]  = ModEffect.Evasion,  [ModAbilityIds.EVASION_40]  = ModEffect.Evasion,
        [ModAbilityIds.DAMAGE_TAKEN_3]  = ModEffect.DamageTaken, [ModAbilityIds.DAMAGE_TAKEN_6]  = ModEffect.DamageTaken,
        [ModAbilityIds.DAMAGE_TAKEN_9]  = ModEffect.DamageTaken, [ModAbilityIds.DAMAGE_TAKEN_12] = ModEffect.DamageTaken,
        [ModAbilityIds.DAMAGE_TAKEN_15] = ModEffect.DamageTaken,
        [ModAbilityIds.ALL_STATS_FLAT_1] = ModEffect.AllStats, [ModAbilityIds.ALL_STATS_FLAT_2] = ModEffect.AllStats,
        [ModAbilityIds.ALL_STATS_FLAT_3] = ModEffect.AllStats, [ModAbilityIds.ALL_STATS_FLAT_4] = ModEffect.AllStats,
        [ModAbilityIds.ALL_STATS_FLAT_5] = ModEffect.AllStats, [ModAbilityIds.ALL_STATS_FLAT_6] = ModEffect.AllStats,
        [ModAbilityIds.MANA_SHIELD] = ModEffect.ManaShield,
        [ModAbilityIds.BLOOD_MAGIC] = ModEffect.BloodMagic,
    };

    private const int MaxStat = 255; // the game's limit for Strength..Accuracy (MsSetSaveParam)

    // A character's equipped weapon and armor, added up for one effect: the sum of the numbers of those abilities.
    // The pieces are read the way MsSetSaveParam reads them: MsGetSaveWeapon with the indexes in PlySave.
    private static int equippedAmount(int chr_id, ModEffect effect)
    {
        if (chr_id < 0 || chr_id >= GridCharacters) return 0;
        PlySave* ply = &Globals.save_data->ply_saves[chr_id];
        return gearAmount(FhCall.MsGetSaveWeapon.fnptr!(ply->wpn_inv_idx, 0), effect)
             + gearAmount(FhCall.MsGetSaveWeapon.fnptr!(ply->arm_inv_idx, 0), effect);
    }

    // Whether a character's weapon or armor has this ability, the 5th slot included; read as equippedAmount does.
    private static bool hasEquipped(int chr_id, ushort ability)
    {
        if (chr_id < 0 || chr_id >= GridCharacters) return false;
        PlySave* ply = &Globals.save_data->ply_saves[chr_id];
        return gearHas(FhCall.MsGetSaveWeapon.fnptr!(ply->wpn_inv_idx, 0), ability)
            || gearHas(FhCall.MsGetSaveWeapon.fnptr!(ply->arm_inv_idx, 0), ability);
    }

    private static bool gearHas(Equipment* gear, ushort ability)
    {
        if (gear == null) return false;
        int slots = hasFifthSlot(gear) ? GearSlotsWithFifth : GearMaxSlots;
        for (int slot = 0; slot < slots; slot++)
            if (gearAbility(gear, slot) == ability) return true;
        return false;
    }

    private static int gearAmount(Equipment* gear, ModEffect effect)
    {
        if (gear == null) return 0;
        int slots = hasFifthSlot(gear) ? GearSlotsWithFifth : GearMaxSlots;
        int total = 0;
        for (int slot = 0; slot < slots; slot++)
        {
            ushort ability = gearAbility(gear, slot);
            if (ModAbilityEffects.TryGetValue(ability, out ModEffect its) && its == effect && abilityLoaded(ability))
                total += autoAbility(ability)->stat_inc_amount;
        }
        return total;
    }

    // ---- flat stats ---------------------------------------------------------------------------------------------

    // From h_MsSetSaveParam, after the game has worked out the stats. The game works them out again from the base
    // stats on every call, so the points are never added twice. Not multiplied by the gear's +x%: added after it.
    // Yuna's points reach her aeons with the rest of her gains (h_MsSetSaveParam).
    private static void addFlatStats(uint chr_id)
    {
        if (chr_id >= GridCharacters) return;
        int      id  = (int)chr_id;
        PlySave* ply = &Globals.save_data->ply_saves[id];

        int all = equippedAmount(id, ModEffect.AllStats);
        ply->strength      = addStat(ply->strength,      all + equippedAmount(id, ModEffect.Strength));
        ply->defense       = addStat(ply->defense,       all + equippedAmount(id, ModEffect.Defense));
        ply->magic         = addStat(ply->magic,         all + equippedAmount(id, ModEffect.Magic));
        ply->magic_defense = addStat(ply->magic_defense, all + equippedAmount(id, ModEffect.MagicDefense));
        ply->agility       = addStat(ply->agility,       all + equippedAmount(id, ModEffect.Agility));
        ply->luck          = addStat(ply->luck,          all + equippedAmount(id, ModEffect.Luck));
        ply->evasion       = addStat(ply->evasion,       all + equippedAmount(id, ModEffect.Evasion));
        ply->accuracy      = addStat(ply->accuracy,      all + equippedAmount(id, ModEffect.Accuracy));
    }

    private static byte addStat(byte stat, int points) => (byte)Math.Min(stat + points, MaxStat);

    // ---- damage: Damage Taken, Mana Shield, Drain, Magic Drain ---------------------------------------------------

    private const int DamageToHp = 1; // MsCalcDamageCommand's targetted_stat for HP

    // From h_MsCalcDamageCommand, last. The game asks for a hit's damage more than once; only the call that has
    // somewhere to write the outcome (param_9) is the hit itself, so what spends MP or heals happens there alone.
    // Damage Taken applies to every call, as the mod's other damage changes do.
    private static uint modAbilityDamage(Chr* attacker, Chr* target, PCommand* command, int targetted_stat, uint* param_9, uint result)
    {
        int damage = (int)result; // a heal comes as a negative number
        if (targetted_stat != DamageToHp || damage <= 0) return result;
        bool hit = param_9 != null;

        int target_id = partyIndex(target);
        if (target_id >= 0)
        {
            int reduction = Math.Min(equippedAmount(target_id, ModEffect.DamageTaken), 100);
            damage -= (int)((long)damage * reduction / 100);

            int damage_per_mp = equippedAmount(target_id, ModEffect.ManaShield);
            if (hit && damage_per_mp > 0) damage = manaShield(target, damage, damage_per_mp);
        }

        int attacker_id = partyIndex(attacker);
        if (hit && attacker_id >= 0 && command != null && damage > 0)
        {
            int percent = (command->command.deals_physical_damage ? equippedAmount(attacker_id, ModEffect.Drain)      : 0)
                        + (command->command.deals_magical_damage  ? equippedAmount(attacker_id, ModEffect.MagicDrain) : 0);
            int dealt   = Math.Min(damage, Math.Max(target->ram.current_hp, 0)); // overkill heals nothing
            if (percent > 0) heal(attacker, (int)((long)dealt * percent / 100));
        }
        return (uint)damage;
    }

    // One of the seven characters on the battle field: their index, else -1.
    private static int partyIndex(Chr* chr)
    {
        if (chr == null) return -1;
        long id = chr - Globals.Battle.player_characters;
        return id >= 0 && id < GridCharacters ? (int)id : -1;
    }

    // Mana Shield: a hit the character survives is paid with MP first, one MP for every damage_per_mp of damage
    // (rounded up); what the MP can't cover goes to HP. A hit that would take the last HP goes through whole.
    // ram.current_hp/current_mp: the values after the hits already worked out in this action.
    private static int manaShield(Chr* target, int damage, int damage_per_mp)
    {
        if (damage >= target->ram.current_hp) return damage;

        int absorbed = (int)Math.Min(damage, (long)Math.Max(target->ram.mp, 0) * damage_per_mp);
        int spent    = (absorbed + damage_per_mp - 1) / damage_per_mp;
        target->ram.mp         = Math.Max(target->ram.mp - spent, 0);
        target->ram.current_mp = Math.Max(target->ram.current_mp - spent, 0);
        return damage - absorbed;
    }

    private static void heal(Chr* chr, int amount)
    {
        if (amount <= 0 || chr->ram.hp <= 0) return; // a fighter who is down is not raised
        chr->ram.hp         = Math.Min(chr->ram.hp + amount, chr->ram.max_hp);
        chr->ram.current_hp = Math.Min(chr->ram.current_hp + amount, chr->ram.max_hp);
    }

    // ---- Blood Magic ----------------------------------------------------------------------------------------------

    // A command's MP cost is paid with HP: the cost x the number. The menu still shows the MP cost; a command is
    // usable while the HP is above what it takes (it never takes the last HP), whatever the MP. Battle only: the
    // menu outside battle spends MP as usual.
    // The game's three places (hook.cs): CommandMpCheck asks the cost and compares it with the MP (the menu greys
    // commands out with it); CommandPrepare asks it again at the turn, compares again and keeps the cost at
    // Chr+0x6CC; CommandPay takes that cost from the MP at the end of the turn.
    private const int BloodMagicMp    = 9999;  // the MP the checks see: the game's limit, so MP never stops a command
    private const int CommandMpCostAt = 0x6CC; // Chr: the MP cost CommandPrepare keeps for CommandPay (a byte)

    private static Chr* bloodMagicChr(int chr_id, out int hp_per_mp)
    {
        hp_per_mp = equippedAmount(chr_id, ModEffect.BloodMagic);
        return hp_per_mp > 0 ? FhCall.MsGetChr.fnptr!(chr_id) : null;
    }

    public int h_CommandMpCheck(int chr_id, Command* command, int extra_mp)
    {
        Chr* chr = bloodMagicChr(chr_id, out int hp_per_mp);
        if (chr == null) return CommandMpCheck.chain_from(h_CommandMpCheck).fnptr!(chr_id, command, extra_mp);

        int mp = chr->ram.mp;
        chr->ram.mp = BloodMagicMp;
        int cost = CommandMpCheck.chain_from(h_CommandMpCheck).fnptr!(chr_id, command, extra_mp);
        chr->ram.mp = mp;
        return cost > 0 && chr->ram.hp <= cost * hp_per_mp ? -1 : cost;
    }

    public int h_CommandPrepare(byte* turn, int arg2)
    {
        Chr* chr = turn == null ? null : bloodMagicChr(*turn, out _); // the turn's first byte: the fighter
        if (chr == null) return CommandPrepare.chain_from(h_CommandPrepare).fnptr!(turn, arg2);

        int mp = chr->ram.mp;
        chr->ram.mp = BloodMagicMp;
        int result = CommandPrepare.chain_from(h_CommandPrepare).fnptr!(turn, arg2);
        chr->ram.mp = mp;
        return result;
    }

    public void h_CommandPay(int chr_id)
    {
        Chr* chr = bloodMagicChr(chr_id, out int hp_per_mp);
        if (chr == null)
        {
            CommandPay.chain_from(h_CommandPay).fnptr!(chr_id);
            return;
        }

        byte* kept = (byte*)chr + CommandMpCostAt;
        int   cost = *kept;
        *kept = 0; // the game pays no MP (and still pays the overdrive gauge)
        CommandPay.chain_from(h_CommandPay).fnptr!(chr_id);
        *kept = (byte)cost;

        if (chr->ram.hp <= 0) return; // down during the turn: nothing to pay with
        int hp_cost = cost * hp_per_mp;
        chr->ram.hp         = Math.Max(chr->ram.hp - hp_cost, 1);
        chr->ram.current_hp = Math.Max(chr->ram.current_hp - hp_cost, 1);
    }
}
