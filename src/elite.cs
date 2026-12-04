using System;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;

namespace ffx_doom;

// Elite monsters. In random encounters only, every spawned monster has a small chance to become an elite:
// more HP, more damage, more Agility, more resistance to harmful statuses, more AP, a piece of gear always, of better
// tier (its zone's highest + 1, GearDrops.cs), and a dark red, bigger model so the player can spot it.
// Scripted battles (bosses, story fights) are never affected.
public unsafe partial class MyModule
{
    // On since 2026-12-04. Set to false and no monster becomes an elite.
    private const bool EliteEnabled = true;

    private const double EliteChance     = 0.05; // rolled for each monster on its own
    private const int    EliteHpMult     = 4;
    private const double EliteDamageMult = 1.75;
    private const int    EliteAgilityBonus = 50; // % more Agility, counted as the game's own +% abilities: stat += stat * % / 100
    private const int    EliteStatusResist = 25; // added to the resistance to each harmful status (0..255, 255: immune)
    private const float  EliteTintR = 0.8f, EliteTintG = 0.4f, EliteTintB = 0.4f; // per-channel multipliers, 1 = unchanged
    private const float  EliteScale = 1.5f;
    private const byte   EliteGearDropChance = byte.MaxValue; // the game's gear chance, 0..255: 255 = always (GearDrops.cs)
    private const int    EliteApMult         = 4;   // the AP an elite gives: the monster's, times this
    private const double EliteOverkillApMult = 1.5; // an overkilled elite: its AP as an elite, times this (not the monster's own overkill AP)

    // Btl.battle_trigger: MsBattleEncountExe (random encounter) writes 1, MsBattleLabelExe (battle started by a script) writes 2.
    private const byte BattleTriggerRandom = 1;

    private const int MonsterSlots = 8;          // monster chr ids are 0x14..0x1B
    private readonly bool[]  _elite          = new bool[MonsterSlots];
    private readonly bool[]  _eliteScaleRead = new bool[MonsterSlots];
    private readonly float[] _eliteScaleX    = new float[MonsterSlots];
    private readonly float[] _eliteScaleY    = new float[MonsterSlots];
    private readonly float[] _eliteScaleZ    = new float[MonsterSlots];
    private byte _lastBattleTrigger;             // the game resets the field once the battle runs, so remember the last one seen

    // Every frame, from post_update.
    private void updateElites()
    {
        byte trigger = Globals.Battle.btl->battle_trigger;
        if (trigger != 0) _lastBattleTrigger = trigger;

        if (Globals.Battle.monster_characters == null)
        {
            Array.Clear(_elite);
            Array.Clear(_eliteScaleRead);
            return;
        }

        for (int slot = 0; slot < MonsterSlots; slot++)
        {
            if (!_elite[slot]) continue;
            Chr*   mon   = Globals.Battle.monster_characters + slot;
            Actor* actor = mon->actor;
            if (actor == null || mon->ram.hp <= 0) continue; // dead: leave the game's own death effects alone

            if (!_eliteScaleRead[slot])
            {
                _eliteScaleRead[slot] = true;
                _eliteScaleX[slot] = actor->chr_scale_vec.X;
                _eliteScaleY[slot] = actor->chr_scale_vec.Y;
                _eliteScaleZ[slot] = actor->chr_scale_vec.Z;
            }
            actor->chr_scale_vec.X = _eliteScaleX[slot] * EliteScale;
            actor->chr_scale_vec.Y = _eliteScaleY[slot] * EliteScale;
            actor->chr_scale_vec.Z = _eliteScaleZ[slot] * EliteScale;

            actor->chr_shade_r_vec.current = actor->chr_shade_r_vec.target = EliteTintR;
            actor->chr_shade_g_vec.current = actor->chr_shade_g_vec.target = EliteTintG;
            actor->chr_shade_b_vec.current = actor->chr_shade_b_vec.target = EliteTintB;
        }
    }

    // From doomMonsters, after the area stats are applied: decides whether this spawn is an elite.
    private void rollElite(Chr* mon, uint chr_id)
    {
        if (!EliteEnabled) return;

        int slot = (int)chr_id - 0x14;
        if (slot < 0 || slot >= MonsterSlots) return;

        _elite[slot] = false;            // the slot may be reused by a new spawn in the same battle
        _eliteScaleRead[slot] = false;
        if (slot == 0) logger.Info($"ELITE roll: battle trigger {_lastBattleTrigger} (1 = random encounter)");

        if (_lastBattleTrigger != BattleTriggerRandom) return;
        if (Random.Shared.NextDouble() >= EliteChance) return;

        _elite[slot] = true;
        mon->ram.max_hp = (int)Math.Min((long)mon->ram.max_hp * EliteHpMult, int.MaxValue);
        mon->ram.hp     = mon->ram.max_hp;
        mon->ram.agility = (byte)Math.Min(mon->ram.agility + mon->ram.agility * EliteAgilityBonus / 100, byte.MaxValue);

        // The harmful statuses of the game's map. The others (Shell, Protect, Reflect, the four Nul, Regen, Haste) are
        // left alone: more resistance to them would only make the elite's own spells fail.
        ref StatusMap r = ref mon->ram.status_resist;
        r.death         = eliteResist(r.death);         r.zombie       = eliteResist(r.zombie);
        r.petrification = eliteResist(r.petrification); r.poison       = eliteResist(r.poison);
        r.power_break   = eliteResist(r.power_break);   r.magic_break  = eliteResist(r.magic_break);
        r.armor_break   = eliteResist(r.armor_break);   r.mental_break = eliteResist(r.mental_break);
        r.confusion     = eliteResist(r.confusion);     r.berserk      = eliteResist(r.berserk);
        r.provoke       = eliteResist(r.provoke);       r.threaten     = eliteResist(r.threaten);
        r.sleep         = eliteResist(r.sleep);         r.silence      = eliteResist(r.silence);
        r.darkness      = eliteResist(r.darkness);      r.slow         = eliteResist(r.slow);

        logger.Info($"ELITE: slot {slot}, model {mon->model_id}, HP {mon->ram.max_hp}, Agi {mon->ram.agility}");
    }

    private static byte eliteResist(byte resist) => (byte)Math.Min(resist + EliteStatusResist, byte.MaxValue);

    // Whether a monster of this battle is an elite (its gear: GearDrops.cs).
    private bool isElite(Chr* mon)
    {
        Chr* monsters = Globals.Battle.monster_characters;
        if (monsters == null || mon == null) return false;
        long slot = mon - monsters;
        return slot >= 0 && slot < MonsterSlots && _elite[slot];
    }

    // 1, except while the game rolls an elite's spoils (eliteSpoilsRoll). Read by HMsApUp (patches.cs), which the game
    // calls in there once per character with the monster's AP: the elite's AP then go through the same area limit.
    private double _eliteApMult = 1;

    // From h_SpoilsRoll, in place of its own roll, for an elite. As there, the loot data is changed for this roll only
    // and put back after: always a piece of gear, and the monster's plain AP even when it is overkilled, so that
    // _eliteApMult is all that tells the two apart.
    private void eliteSpoilsRoll(int killer_id, Chr* mon, ChrLoot* loot, int overkill, int flags)
    {
        byte   chance      = loot->drop_chance_equipment;
        ushort ap_overkill = loot->ap_overkill;
        loot->drop_chance_equipment = EliteGearDropChance;
        loot->ap_overkill           = loot->ap;
        _eliteApMult                = overkill != 0 ? EliteApMult * EliteOverkillApMult : EliteApMult;
        try     { SpoilsRoll.chain_from(h_SpoilsRoll).fnptr!(killer_id, mon, loot, overkill, flags); }
        finally { loot->drop_chance_equipment = chance; loot->ap_overkill = ap_overkill; _eliteApMult = 1; }
    }

    // From h_MsCalcDamageCommand: damage dealt by an elite is multiplied; healing is left alone.
    private uint applyEliteDamage(Chr* attacker, uint result)
    {
        int slot = attacker->id - 0x14;
        if (slot < 0 || slot >= MonsterSlots || !_elite[slot]) return result;
        if (result == 0 || result >= 0x80000000) return result; // nothing, or healing (stored as a negative number)
        return (uint)Math.Min(result * EliteDamageMult, 0x7FFFFFFF); // the fraction is dropped
    }
}
