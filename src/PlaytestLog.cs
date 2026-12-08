using System;
using System.Text;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// Numbers for a playtest (2026-12-07), in the mod's log, to set the monster damage model (docs/tidus-benchmark.md)
// against the game:
//  - "Hit": every hit a monster lands on the party, as MsCalcDamageCommand gives it once the mod's changes are in
//    (Defense, elites, Cheer and Focus, the gear's abilities). What the game does after that is NOT in the number:
//    critical hits, elements and Nul, Protect and Shell, Defend, the damage limit. The line says what is needed to
//    work those out: the command's elements and class, the target's Protect and Shell.
//  - "Party": every joined character's stats and gear abilities, when the battles move to another zone and every
//    PlaytestLevelStep of Tidus's levels.
// To be turned off before a release: it writes a line per hit.
// A mistake in here must never end a battle: both entry points catch what they throw and say it in the log once.
public unsafe partial class MyModule
{
    private const bool PlaytestLog       = true;
    private const int  PlaytestLevelStep = 5;

    private static readonly string[] PartyNames = ["Tidus", "Yuna", "Auron", "Kimahri", "Wakka", "Lulu", "Rikku"];

    private Areas? _playtestZone;
    private int    _playtestLevel;
    private bool   _playtestFailed;

    private void playtestFailure(Exception e)
    {
        if (!_playtestFailed) logger.Error($"Playtest log: {e}");
        _playtestFailed = true;
    }

    // A command's id from its row: the table it is in gives the first digit (3 command.bin, 4 monmagic1, 6 monmagic2)
    // and its place in the table the rest. 0 when the row is in none of the three.
    private static int commandId(Command* command)
    {
        (nint table, int id_base)[] tables = [(CommandTable, 0x3000), (MonMagic1Table, 0x4000), (MonMagic2Table, 0x6000)];
        foreach ((nint table, int id_base) in tables)
        {
            byte*        container = excelTable(table);
            ExcelHeader* header    = excelHeader(table);
            if (container == null || header == null || header->element_size == 0) continue;

            long offset = (byte*)command - (container + header->data_start);
            if (offset < 0 || offset >= (long)header->length * header->element_size) continue;
            return id_base | (header->index_first + (int)(offset / header->element_size));
        }
        return 0;
    }

    // From h_MsCalcDamageCommand, with its result. The game asks for a hit's damage more than once: the hit itself
    // is the call that has somewhere to write the outcome (param_9), as in modAbilityDamage.
    private void logPartyHit(Chr* attacker, Chr* target, PCommand* command, int dmg_formula, int power, int targetted_stat, uint* param_9, uint result)
    {
        try     { writePartyHit(attacker, target, command, dmg_formula, power, targetted_stat, param_9, result); }
        catch (Exception e) { playtestFailure(e); }
    }

    private void writePartyHit(Chr* attacker, Chr* target, PCommand* command, int dmg_formula, int power, int targetted_stat, uint* param_9, uint result)
    {
        int damage = (int)result;
        if (attacker == null || target == null || command == null || param_9 == null) return;
        if (targetted_stat != DamageToHp || damage <= 0) return;
        if (target->id >= 18 || attacker->id < 0x14) return; // a monster hitting a character or an aeon

        Command*    c    = &command->command;
        int         file = monsterFile(attacker);
        MonsterRow? row  = monsterRow(file, getArea(getFieldName()), out MonsterRow? baseRow, out _);
        string      who  = target->id < PartyNames.Length ? PartyNames[target->id] : $"chr {target->id}";
        int         max  = (int)target->ram.max_hp;

        logger.Info($"Hit: m{file:D3} {(row ?? baseRow)?.Name}{(isElite(attacker) ? " (elite)" : "")} cmd 0x{commandId(c):X4} f{dmg_formula} p{power} x{c->hit_count}" +
                    $" {(c->deals_physical_damage ? "phys" : c->deals_magical_damage ? "mag" : "none")} elem 0x{(byte)c->element:X2}" +
                    $" -> {who} dmg {damage} = {(max > 0 ? 100.0 * damage / max : 0):F0}% of {max} HP (at {target->ram.hp})," +
                    $" Def {target->ram.defense} MDef {target->ram.magic_defense}," +
                    $" protect {target->ram.status_suffer_turns_left.protect} shell {target->ram.status_suffer_turns_left.shell}");
    }

    // From h_BattleFirstTurns, once at the start of every battle.
    private void logPartySnapshot()
    {
        try     { writePartySnapshot(); }
        catch (Exception e) { playtestFailure(e); }
    }

    private void writePartySnapshot()
    {
        Areas    zone  = getArea(getFieldName());
        PlySave* tidus = &Globals.save_data->ply_saves[PlySaveId.PC_TIDUS];
        int      level = tidus->slv_spent + tidus->slv_available;
        if (_playtestZone == zone && level < _playtestLevel + PlaytestLevelStep) return;
        _playtestZone  = zone;
        _playtestLevel = level;

        for (int chr = 0; chr < GridCharacters; chr++)
        {
            PlySave* ply = &Globals.save_data->ply_saves[chr];
            if (!ply->join) continue;
            logger.Info($"Party in {zone}: {PartyNames[chr]} lv {ply->slv_spent + ply->slv_available} HP {ply->max_hp} MP {ply->max_mp}" +
                        $" Str {ply->strength} Def {ply->defense} Mag {ply->magic} MDef {ply->magic_defense} Agi {ply->agility}" +
                        $" Luck {ply->luck} Eva {ply->evasion} Acc {ply->accuracy}" +
                        $" | weapon{gearAbilityList(FhCall.MsGetSaveWeapon.fnptr!(ply->wpn_inv_idx, 0))}" +
                        $" | armor{gearAbilityList(FhCall.MsGetSaveWeapon.fnptr!(ply->arm_inv_idx, 0))}");
        }
    }

    // ---- critical hits ---------------------------------------------------------------------------------------------

    // The game's crit check (FFX.exe 0x389690): a hit that can crit (Command.can_crit) crits when a roll of 0..100 is
    // below attacker Luck - target Luck + attacker Luck stacks + target Jinx stacks + the crit bonus (the gear's,
    // BaseCritBonus on the party, for commands with gives_crit_bonus; else the command's own). It always crits when the
    // attacker has the bit below (Hero Drink, Miracle Drink) or when a battle debug byte is on.
    private const nint AlwaysCritDebugFlag = 0xD2A90D; // read by the check at 0x38970A
    private const int  ChrAlwaysCrit       = 0x640;    // Chr: bit 0x10, read by the check at 0x389701

    // From h_CritCheck, after the game's check and before the mod puts the stats back: the numbers the game used.
    // A line for every hit that could crit, the party's and the monsters' (on the party, it says which Hit lines doubled).
    private void logCrit(Chr* attacker, Chr* target, Command* command, int damage, int result)
    {
        try     { writeCrit(attacker, target, command, damage, result); }
        catch (Exception e) { playtestFailure(e); }
    }

    private void writeCrit(Chr* attacker, Chr* target, Command* command, int damage, int result)
    {
        if (command == null || !command->can_crit || damage <= 0) return;
        int  bonus  = command->gives_crit_bonus ? attacker->ram.wpn_crit_bonus : command->crit_bonus;
        int  chance = attacker->ram.luck - target->ram.luck + attacker->ram.luck_stacks + target->ram.jinx_stacks + bonus;
        bool forced = (((byte*)attacker)[ChrAlwaysCrit] & 0x10) != 0 || FhUtil.get_at<byte>(AlwaysCritDebugFlag) != 0;
        logger.Info($"Crit: {fighterName(attacker)} -> {fighterName(target)} cmd 0x{commandId(command):X4}" +
                    $" chance {100.0 * Math.Clamp(chance, 0, 101) / 101:F0}% (Luck {attacker->ram.luck} vs {target->ram.luck}, bonus {bonus})" +
                    (forced ? " FORCED" : "") + (result != damage ? " -> CRIT" : " -> no"));
    }

    private static string fighterName(Chr* chr) =>
        chr->id < PartyNames.Length ? PartyNames[chr->id] : chr->id < 0x14 ? $"chr {chr->id}" : $"m{monsterFile(chr):D3}";

    // The ids of a piece's abilities, the 5th slot included; " none" for no piece or no ability.
    private static string gearAbilityList(Equipment* gear)
    {
        StringBuilder list = new();
        int slots = gear == null ? 0 : hasFifthSlot(gear) ? GearSlotsWithFifth : GearMaxSlots;
        for (int slot = 0; slot < slots; slot++)
        {
            ushort ability = gearAbility(gear, slot);
            if (ability != NoAbility && ability != 0) list.Append($" {ability:X4}");
        }
        return list.Length == 0 ? " none" : list.ToString();
    }
}
