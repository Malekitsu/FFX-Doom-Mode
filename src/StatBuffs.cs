using System;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// Cheer, Focus, Aim, Reflex and Luck on one party member, Jinx on one enemy (the user's design, 2026-12-04), once. On
// someone who already has it, the command misses.
//  - Cheer: +25% to the physical damage they deal, -20% to the physical damage they take.
//  - Focus: the same for magical damage.
//    Physical is the damage worked out from Strength, magical the one from Magic: the formula decides, as in the
//    game, not the command's class (applyStatBuffs).
//  - Aim: +25 Accuracy. Reflex: +25 Evasion.
//  - Luck: +15 Luck. Jinx: -15 Luck.
// The game's: the whole party (Jinx: all enemies), +1 stack per use up to 5 (FFX.exe 0x38D730). Each Cheer or Focus
// stack adds 1 to Strength or Magic inside the formula and takes 1/15 off the damage taken (0x389CD2, 0x389DB2); each
// Aim or Reflex stack adds or takes 10 to the chance to hit itself; each Luck or Jinx stack 1 to the chance to hit and
// to crit (HitCheck, CritCheck, hook.cs).
// The state stays the game's own bytes, Chr.ram.cheer_stacks..jinx_stacks (now 0 or 1), which the game clears at the
// start of a battle as before; a KO no longer clears them (h_KoClearStatuses). Only the effects change:
// h_MsCalcDamageCommand (patches.cs) runs the game's formulas with Cheer and Focus at 0 and applyStatBuffs adds the
// mod's; the hit and crit checks run with the other stacks at 0 and the Accuracy, Evasion and Luck they give (CheckStats).
// The white magic buffs cost less turn time (BuffCommandRanks), so buffing again after a KO is quicker.
public unsafe partial class MyModule
{
    private const nint CommandTable    = 0xD2A92C;    // command.bin: PCommand (same kind of pointer as ItemTable, gridreset.cs); a row is com_id & 0xFFF
    private const nint MonMagic1Table  = 0xD2A930;    // monmagic1.bin and monmagic2.bin: the monsters' own commands, Command rows;
    private const nint MonMagic2Table  = 0xD2A934;    // a row is com_id & 0xFFF (ids 0x4000 and 0x6000 on)
    private const byte OneAllyTargets  = 0b1001_0001; // flags_target: one party member, no switching sides (as Entrust and Auto-Life)
    private const byte OneEnemyTargets = 0b1001_0011; // flags_target: one enemy, no switching sides (as Lancet)
    private const int  BuffDamageDealt = 125;         // % of their kind of damage (Cheer physical, Focus magical) a buffed fighter deals
    private const int  BuffDamageTaken = 80;          // % of their kind of damage a buffed fighter takes
    private const int  AimAccuracy     = 25;          // Accuracy an Aim gives for the chance to hit
    private const int  ReflexEvasion   = 25;          // Evasion a Reflex gives
    private const int  LuckWorth       = 15;          // Luck a Luck gives, and a Jinx takes
    private const int  HitMiss         = 1;           // HitCheck (hook.cs)

    // A buff's bit in Command.flags_buffs_stat is also its stack's place from Chr.ram.cheer_stacks:
    // cheer, aim, focus, reflex, luck, jinx.
    private const int    CheerBit = 0, AimBit = 1, FocusBit = 2, ReflexBit = 3, LuckBit = 4, JinxBit = 5;
    private const ushort OneTimeBuffs = 1 << CheerBit | 1 << AimBit | 1 << FocusBit | 1 << ReflexBit | 1 << LuckBit | 1 << JinxBit;

    // Their commands (row in command.bin = com_id & 0xFFF) and who they now target.
    private static readonly (int row, byte targets)[] OneTimeBuffCommands =
    [
        (0x01A, OneAllyTargets), (0x01B, OneAllyTargets), (0x01C, OneAllyTargets), // PCOM_CHEER, AIM, FOCUS
        (0x01D, OneAllyTargets), (0x01E, OneAllyTargets), (0x01F, OneEnemyTargets), // PCOM_REFLEX, LUCK, JINX
    ];

    // Turn time of the white magic buffs (the user's numbers, 2026-12-04): Command.ctb_rank, the delay after the action
    // is tick x rank (Attack: 3). The Nul spells are already 2; Haste (4) and Hastega (6) stay the game's.
    private static readonly (int row, byte rank)[] BuffCommandRanks =
    [
        (0x03A, 2), (0x03B, 2), (0x03C, 2), (0x03E, 2), // PCOM_SHELL, PROTECT, REFLECT, REGEN (the game: 3)
    ];

    private const int BuffStackCount = 6; // cheer, aim, focus, reflex, luck, jinx, one byte each from Chr.ram.cheer_stacks

    private static byte* buffStacks(Chr* chr) => &chr->ram.cheer_stacks;

    // The commands' targets and ranks. Set in the table the game has loaded, so they hold for every language; called
    // every frame because the game can load its tables again.
    private static void changeBuffCommands()
    {
        endSpellMiss(); // a miss of the frame before (h_HitCheck)
        ExcelHeader* header = excelHeader(CommandTable);
        if (header == null || header->element_size != sizeof(PCommand)) return;
        foreach ((int row, byte targets) in OneTimeBuffCommands)
            excelEntry<PCommand>(CommandTable, row)->command.flags_target = targets;
        foreach ((int row, byte rank) in BuffCommandRanks)
            excelEntry<PCommand>(CommandTable, row)->command.ctb_rank = rank;
    }

    // The damage formulas that work from Strength and from Magic (MsCalcDamageCommand, FFX.exe 0x389BF0).
    private static readonly int[] StrengthFormulas = [1, 2, 14, 17, 18, 19];
    private static readonly int[] MagicFormulas    = [3, 4, 15, 20];

    // The monsters' own commands get the class their damage formula says: physical from Strength, magical from Magic
    // (the user, 2026-12-07). In the game's data many special moves have neither class, and what goes by the class
    // skipped them: Defend and Sentinel (FFX.exe 0x38A7D0), Power Break and Magic Break on the attacker (0x389290).
    // Protect and Shell are expected to go by it too; where the game applies them was not found.
    // A command whose class and formula disagree (Venom: a Magic formula, physical class) takes the formula's.
    // Only commands that take HP away. command.bin is left alone: its rows are the party's commands, also when a
    // monster uses one (Jump, Flare). Called every frame, as changeBuffCommands.
    private static void classMonsterCommands()
    {
        foreach (nint table in new[] { MonMagic1Table, MonMagic2Table })
        {
            byte*        container = excelTable(table);
            ExcelHeader* header    = excelHeader(table);
            if (container == null || header == null || header->element_size != sizeof(Command)) continue;

            Command* command = (Command*)(container + header->data_start);
            for (int row = 0; row < header->length; row++, command++)
            {
                if (!command->damages_hp || command->is_heal || command->power == 0) continue;
                bool physical = Array.IndexOf(StrengthFormulas, (int)command->dmg_formula) >= 0;
                bool magical  = Array.IndexOf(MagicFormulas,    (int)command->dmg_formula) >= 0;
                if (!physical && !magical) continue;
                command->deals_physical_damage = physical;
                command->deals_magical_damage  = magical;
            }
        }
    }

    // A KO keeps the six buffs (the user's rule, 2026-12-04). The game clears every status and every stack in one
    // function (KoClearStatuses, hook.cs); the stacks are put back right after it. Haste, Protect and the other
    // statuses still go.
    public void h_KoClearStatuses(int chr_id, int ko_bit)
    {
        Chr* chr = FhCall.MsGetChr.fnptr!(chr_id);
        if (chr == null)
        {
            KoClearStatuses.chain_from(h_KoClearStatuses).fnptr!(chr_id, ko_bit);
            return;
        }

        Span<byte> kept = stackalloc byte[BuffStackCount];
        new ReadOnlySpan<byte>(buffStacks(chr), BuffStackCount).CopyTo(kept);
        KoClearStatuses.chain_from(h_KoClearStatuses).fnptr!(chr_id, ko_bit);
        kept.CopyTo(new Span<byte>(buffStacks(chr), BuffStackCount));
    }

    // The stats the hit and crit checks read, for the length of one check: the game's Aim, Reflex, Luck and Jinx stacks
    // at 0, the mod's Accuracy, Evasion and Luck in their place, all put back by restore().
    // Both checks read the Luck only as "attacker's Luck - target's Luck", so Luck and Jinx go on that difference, on
    // one side: a Jinx on a monster with Luck 1 still counts 15 in full (the byte can't go below 0).
    private struct CheckStats
    {
        private readonly Chr* attacker, target;
        private readonly byte aim, reflex, luck_stacks, jinx_stacks, accuracy, evasion, attacker_luck, target_luck;

        public CheckStats(Chr* attacker, Chr* target)
        {
            this.attacker = attacker;                   this.target = target;
            aim           = attacker->ram.aim_stacks;   reflex      = target->ram.reflex_stacks;
            luck_stacks   = attacker->ram.luck_stacks;  jinx_stacks = target->ram.jinx_stacks;
            accuracy      = attacker->ram.accuracy;     evasion     = target->ram.evasion;
            attacker_luck = attacker->ram.luck;         target_luck = target->ram.luck;

            int edge = luckChange(attacker) - luckChange(target); // read before the stacks go to 0
            attacker->ram.aim_stacks  = 0; target->ram.reflex_stacks = 0;
            attacker->ram.luck_stacks = 0; target->ram.jinx_stacks   = 0;
            if (aim    > 0) attacker->ram.accuracy = raised(accuracy, AimAccuracy);
            if (reflex > 0) target->ram.evasion    = raised(evasion,  ReflexEvasion);
            if (edge   > 0) attacker->ram.luck     = raised(attacker_luck,  edge);
            if (edge   < 0) target->ram.luck       = raised(target_luck,   -edge);
        }

        // Every byte back as it was, the same fighter on both sides included.
        public void restore()
        {
            attacker->ram.aim_stacks  = aim;         target->ram.reflex_stacks = reflex;
            attacker->ram.luck_stacks = luck_stacks; target->ram.jinx_stacks   = jinx_stacks;
            attacker->ram.accuracy    = accuracy;    target->ram.evasion       = evasion;
            attacker->ram.luck        = attacker_luck;
            target->ram.luck          = target_luck;
        }

        private static int  luckChange(Chr* chr)        => (chr->ram.luck_stacks > 0 ? LuckWorth : 0) - (chr->ram.jinx_stacks > 0 ? LuckWorth : 0);
        private static byte raised(byte value, int by)  => (byte)Math.Min(value + by, byte.MaxValue);
    }

    // A command that only gives these buffs (the six above) misses a target that already has the one it gives. A Mix that
    // gives one along with other effects (Hyper Vitality, Ultra NulAll...) goes on as in the game. Otherwise the game's
    // check runs with the mod's stats (CheckStats), whatever the stack, even where a command gave more than 1 at a time.
    public int h_HitCheck(Chr* attacker, Chr* target, Command* command, byte* info, int mode)
    {
        if (command == null || attacker == null || target == null)
            return HitCheck.chain_from(h_HitCheck).fnptr!(attacker, target, command, info, mode);

        endSpellMiss();
        int   given  = onlyGivesStatBuffs(command) ? command->flags_buffs_stat & OneTimeBuffs : 0;
        byte* stacks = buffStacks(target);
        for (int bit = 0; given != 0; bit++, given >>= 1)
        {
            if ((given & 1) == 0 || stacks[bit] == 0) continue;
            missLikeSpell(command);
            return HitMiss;
        }

        CheckStats stats = new(attacker, target);
        try     { return HitCheck.chain_from(h_HitCheck).fnptr!(attacker, target, command, info, mode); }
        finally { stats.restore(); }
    }

    // On a miss the game makes the target dodge, unless the command is magical: then it only shows Miss, as a spell
    // that does not land (FFX.exe 0x38E878, right after the hit check). These buffs have no class, so a buff that is
    // already there made the target dodge (the user, 2026-12-07). For that miss the command is magical, just long enough
    // for the game to read it: put back at the next check, or at the next frame (changeBuffCommands).
    private static Command* _spellMiss;

    private static void missLikeSpell(Command* command)
    {
        endSpellMiss();
        if (command->deals_magical_damage) return;
        command->deals_magical_damage = true;
        _spellMiss = command;
    }

    private static void endSpellMiss()
    {
        if (_spellMiss == null) return;
        _spellMiss->deals_magical_damage = false;
        _spellMiss = null;
    }

    // Read from the command itself, not from where it lies: no damage, no status, no Mix effect, only the buffs.
    private static bool onlyGivesStatBuffs(Command* command)
    {
        if ((command->flags_buffs_stat & OneTimeBuffs) == 0 || command->flags_buffs_mix != 0 || (command->flags_damage & 0b11) != 0)
            return false;
        byte* statuses = (byte*)&command->status_map;
        for (int i = 0; i < sizeof(StatusMap); i++)
            if (statuses[i] != 0) return false;
        return true;
    }

    // The party's crit bonus with Attack and the physical skills (Command.flags_damage bit 3) is a fixed 5 (the user's
    // rule, 2026-12-05), plus the Luck difference as before. The game's is the gear's: Chr.ram.wpn_crit_bonus = weapon
    // crit_bonus + armor crit_bonus (3 + 3 on almost every piece, MsSetRamChrParam 0x39C877), read only by CritCheck.
    // Monsters keep theirs, and commands with their own crit_bonus (Overdrives, Jump...) keep it.
    private const byte BaseCritBonus  = 5;
    private const int  FirstMonsterId = 0x14; // chr ids 0x14..0x1B are the monster slots (elite.cs); below: characters and aeons

    public int h_CritCheck(Chr* attacker, Chr* target, Command* command, uint* flags, int damage)
    {
        if (attacker == null || target == null)
            return CritCheck.chain_from(h_CritCheck).fnptr!(attacker, target, command, flags, damage);

        CheckStats stats    = new(attacker, target);
        byte       gearCrit = attacker->ram.wpn_crit_bonus;
        if (attacker->id < FirstMonsterId) attacker->ram.wpn_crit_bonus = BaseCritBonus;
        try
        {
            int result = CritCheck.chain_from(h_CritCheck).fnptr!(attacker, target, command, flags, damage);
            if (PlaytestLog) logCrit(attacker, target, command, damage, result); // PlaytestLog.cs: before the stats go back
            return result;
        }
        finally { attacker->ram.wpn_crit_bonus = gearCrit; stats.restore(); }
    }

    // From h_MsCalcDamageCommand. The kind of damage is the formula's, as in the game: worked out from Strength it is
    // physical (Cheer), from Magic magical (Focus); a share of HP or a fixed amount is neither. Until 2026-12-07 it was
    // the command's class (Command.flags_damage), which overdrives and many special moves do not have: Cheer and
    // Focus skipped them (found on Kimahri's Jump). Healing is left alone. The game also asks for damage with no
    // command (a fighter's setup): left alone.
    private static uint applyStatBuffs(Chr* attacker, Chr* target, PCommand* pcommand, nint dmg_formula, uint result)
    {
        if (result == 0 || result >= 0x80000000 || pcommand == null || attacker == null || target == null) return result;

        long damage = result;
        if      (Array.IndexOf(StrengthFormulas, (int)dmg_formula) >= 0) damage = buffedDamage(damage, attacker->ram.cheer_stacks, target->ram.cheer_stacks);
        else if (Array.IndexOf(MagicFormulas,    (int)dmg_formula) >= 0) damage = buffedDamage(damage, attacker->ram.focus_stacks, target->ram.focus_stacks);
        return (uint)Math.Min(damage, 0x7FFFFFFFL);
    }

    private static long buffedDamage(long damage, byte attacker_has, byte target_has)
    {
        if (attacker_has > 0) damage = damage * BuffDamageDealt / 100;
        if (target_has   > 0) damage = damage * BuffDamageTaken / 100;
        return damage;
    }
}
