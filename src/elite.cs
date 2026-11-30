using System;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;

namespace ffx_doom;

// Elite monsters. In random encounters only, every spawned monster has a small chance to become an elite:
// more HP, more damage, and a dark red, bigger model so the player can spot it.
// Scripted battles (bosses, story fights) are never affected.
public unsafe partial class MyModule
{
    // Off for now: no monster becomes an elite. Set to true to bring them back.
    private const bool EliteEnabled = false;

    private const double EliteChance     = 0.05;
    private const int    EliteHpMult     = 5;
    private const uint   EliteDamageMult = 2;
    private const float  EliteTintR = 0.8f, EliteTintG = 0.4f, EliteTintB = 0.4f; // per-channel multipliers, 1 = unchanged
    private const float  EliteScale = 1.5f;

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
        logger.Info($"ELITE: slot {slot}, model {mon->model_id}, HP {mon->ram.max_hp}");
    }

    // From h_MsCalcDamageCommand: damage dealt by an elite is multiplied; healing is left alone.
    private uint applyEliteDamage(Chr* attacker, uint result)
    {
        int slot = attacker->id - 0x14;
        if (slot < 0 || slot >= MonsterSlots || !_elite[slot]) return result;
        if (result == 0 || result >= 0x80000000) return result; // nothing, or healing (stored as a negative number)
        return (uint)Math.Min((ulong)result * EliteDamageMult, 0x7FFFFFFFUL);
    }
}
