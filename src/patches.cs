using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Fahrenheit;
using Fahrenheit.Events;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// =============================================================================
// ENUMS
// =============================================================================

public enum Areas : ushort
{
    System = 0x0000,
    Test00 = 0x0002,
    Test10 = 0x0005,
    Text11 = 0x0006,
    DreamZanarkand = 0x000A, // znkd
    BaajTemple = 0x001E, // bjyt
    CidShip = 0x0032, // cdsp
    Besaid = 0x0041, // bsil
    ShipLiki = 0x005F, // slik
    Kilika = 0x0083, // klyt
    Luca = 0x00A5, // lchb
    MiihenHighroad = 0x00D2, // mihn
    MushroomRock = 0x00DC, // kino
    Moonflow = 0x00F5, // genk
    ThunderPlains = 0x012C, // kami
    MacalaniaForest = 0x0136, // mcfr
    MacalaniaLake = 0x014A, // maca
    MacalaniaTemple = 0x0154, // mcyt
    Bikanel = 0x015E, // bika
    AlBhedHome = 0x0168, // azit
    Airship = 0x017C, // hiku
    Bevelle = 0x0195, // stbv
    BevelleTemple = 0x019A, // bvyt
    CalmLands = 0x01A9, // nagi
    RemiemTemple = 0x01BD, // lmyt
    MtGagazet = 0x01E5, // mtgz
    ZanarkandRuins = 0x01F4, // zkrn
    ZanarkandDome = 0x0203, // dome
    SinBattle = 0x0235, // ssbt
    InsideSin = 0x0244, // sins
    OmegaRuins = 0x024E, // omeg
    BattleSim = 0x0259, // zzzz
    TestToriyama = 0x0262, // tori
}

public unsafe partial class MyModule
{
    // =============================================================================
    // CONSTANTS - Boss HP Values
    // =============================================================================
    
    private const int BossHpTros = 2200;
    private const int BossHpKimahri = 750;
    private const int BossHpSinLiki = 2000;
    private const int BossHpSinSpawn = 200;
    private const int BossHpOchu = 4649;
    private const int BossHpGunoTentacle = 450;
    private const int BossHpGunoBody = 3000;
    private const int BossHpAlbhedShooter = 6000;
    private const int BossHpAuronFight1 = 255;
    private const int BossHpAuronFight2 = 1800;
    private const int BossHpBikorn = 1875;
    private const int BossHpPiros = 850;
    private const int BossHpBelgemine = 8000;
    private const int BossHpChocoboEater = 10000;
    private const int BossHpGhyScale = 12000;
    private const int BossHpGhyHead = 4000;
    private const int BossHpGhyArms = 800;
    private const int BossHpMoonflowOchu = 7200;
    private const int BossHpMoonflowIxion = 6000;
    private const int BossHpMoonflowBoss = 4000;
    private const int BossHpThunderBoss = 3600;
    private const int BossHpSphereBoss = 12000;
    private const int BossHpMacaLakeStrong = 18000;
    private const int BossHpMacaLakeAlbhed = 16000;
    private const int BossHpSeymour1 = 6000;
    private const int BossHpSeymourGuards = 2000;
    private const int BossHpAnima = 18000;
    private const int BossHpAeonValefor = 8000;
    private const int BossHpAeonIfrit = 12000;
    private const int BossHpAeonIxion = 20000;
    private const int BossHpSeymour2 = 36000;
    private const int BossHpCalmBoss = 64000;
    private const int BossHpCalmShiva = 15000;
    private const int BossHpSeymour3 = 70000;
    private const int BossHpRonso = 9999;
    private const int BossHpSinCore = 80000;
    private const int BossHpJecht = 95000;
    private const int BossHpBraska = 60000;

    // Hard Mode Toggle - set to true for 1.5x difficulty
    private const bool HardMode = false;
    private const double HardModeMultiplier = 1.5;

    // =============================================================================
    // STATIC DATA - Area Configuration
    // =============================================================================

    private Dictionary<Areas, int> areaApValues = new Dictionary<Areas, int>
    {
        { Areas.System, 0 },
        { Areas.Test00, 0 },
        { Areas.Test10, 0 },
        { Areas.Text11, 0 },
        { Areas.DreamZanarkand, 1 },
        { Areas.BaajTemple, 3 },
        { Areas.CidShip, 3 },
        { Areas.Besaid, 4 },
        { Areas.ShipLiki, 5 },
        { Areas.Kilika, 10 },
        { Areas.Luca, 15 },
        { Areas.MiihenHighroad, 20 },
        { Areas.MushroomRock, 30 },
        { Areas.Moonflow, 36 },
        { Areas.ThunderPlains, 46 },
        { Areas.MacalaniaForest, 54 },
        { Areas.MacalaniaLake, 60 },
        { Areas.MacalaniaTemple, 60 },
        { Areas.Bikanel, 70 },
        { Areas.AlBhedHome, 75 },
        { Areas.Airship, 75 },
        { Areas.Bevelle, 85 },
        { Areas.BevelleTemple, 85 },
        { Areas.CalmLands, 90 },
        { Areas.RemiemTemple, 100 },
        { Areas.MtGagazet, 100 },
        { Areas.ZanarkandRuins, 110 },
        { Areas.ZanarkandDome, 115 },
        { Areas.SinBattle, 130 },
        { Areas.InsideSin, 130 },
        { Areas.OmegaRuins, 150 },
        { Areas.BattleSim, 0 },
        { Areas.TestToriyama, 90 },
    };

    // =============================================================================
    // HELPER METHODS
    // =============================================================================

    private string getFieldName()
    {
        return fieldName(&Globals.Battle.btl->field_name[0]);
    }

    // The four letters getArea knows an area by, from a field name of the game (the battle's, or one of the field list).
    private static string fieldName(byte* fn)
    {
        return $"{(char)*fn}{(char)*(fn + 1)}{(char)*(fn + 2)}{(char)*(fn + 3)}";
    }

    public Areas getArea(string name)
    {
        return name switch
        {
            "znkd" => Areas.DreamZanarkand,
            "bjyt" => Areas.BaajTemple,
            "cdsp" => Areas.CidShip,
            "bsil" => Areas.Besaid,
            "slik" => Areas.ShipLiki,
            "klyt" => Areas.Kilika,
            "lchb" => Areas.Luca,
            "mihn" => Areas.MiihenHighroad,
            "kino" => Areas.MushroomRock,
            "genk" => Areas.Moonflow,
            "kami" => Areas.ThunderPlains,
            "mcfr" => Areas.MacalaniaForest,
            "maca" => Areas.MacalaniaLake,
            "mcyt" => Areas.MacalaniaTemple,
            "bika" => Areas.Bikanel,
            "azit" => Areas.AlBhedHome,
            "hiku" => Areas.Airship,
            "stbv" => Areas.Bevelle,
            "bvyt" => Areas.BevelleTemple,
            "nagi" => Areas.CalmLands,
            "lmyt" => Areas.RemiemTemple,
            "mtgz" => Areas.MtGagazet,
            "zkrn" => Areas.ZanarkandRuins,
            "dome" => Areas.ZanarkandDome,
            "ssbt" => Areas.SinBattle,
            "sins" => Areas.InsideSin,
            "omeg" => Areas.OmegaRuins,
            "zzzz" => Areas.BattleSim,
            "tori" => Areas.TestToriyama,
            _ => Areas.System
        };
    }

    public uint HMsApUp(int chr_id, Chr* chr, int base_ap, uint param_4)
    {
        if (chr->stat_escape_flag) return param_4;
        if (chr_id > 6) return param_4;

        PlySave* chr_save = &Globals.save_data->ply_saves[chr_id];
        int levels_gained = chr_save->slv_spent + chr_save->slv_available;


        int ap_gained = (int)chr_save->ap;
        for (int i = levels_gained; i > 0; i--)
        {
            ap_gained += apForNextLevel(i);
        }

        string field_name = getFieldName();

        int baseAP = (int)base_ap;

        SaveData* saveData = Globals.save_data;

        PlySave* currentPlySave = chr_id switch
        {
            0 => &saveData->ply_saves[PlySaveId.PC_TIDUS],
            1 => &saveData->ply_saves[PlySaveId.PC_YUNA],
            2 => &saveData->ply_saves[PlySaveId.PC_AURON],
            3 => &saveData->ply_saves[PlySaveId.PC_KIMAHRI],
            4 => &saveData->ply_saves[PlySaveId.PC_WAKKA],
            5 => &saveData->ply_saves[PlySaveId.PC_LULU],
            6 => &saveData->ply_saves[PlySaveId.PC_RIKKU],
            _ => null
        };

        // The base stats are set at the start of a game and on load (CharacterStats.cs).

        Areas currentArea = getArea(field_name);
        int areaLevel = areaApValues[currentArea];
        if (currentPlySave->joined || areaLevel >= 30)
        {
            Globals.Battle.reward_data->in_battle[chr_id] = true;
            Globals.Battle.reward_data->shared_ap[chr_id] = true;
            try
            {

                //CHANGE AP

                double ap = baseAP * _eliteApMult; // elite.cs: 1 unless these are an elite's AP
                if (HardMode){
                    ap *= HardModeMultiplier;
                }
                if (chr->in_battle != 0 && chr->stat_death == 0)
                {
                    if (chr->ram.auto_ability_effects.has_gillionaire) param_4 = 2;

                    if (chr->ram.auto_ability_effects.has_triple_ap) ap *= 3;
                    else if (chr->ram.auto_ability_effects.has_double_ap) ap *= 2;
                }

                // The area limit applies level by level (cappedAp). This runs once per defeated monster, and the game
                // only turns AP into levels after the battle: the AP already waiting from this battle counts as progress.
                bool   calmLands = currentArea == Areas.TestToriyama || currentArea == Areas.CalmLands;
                double progress  = chr_save->ap + (double)Globals.Battle.reward_data->get_ap_temp[chr_id];
                ap = Math.Round(cappedAp(levels_gained, progress, areaLevel, calmLands, ap));

                logger.Info("Area: " + currentArea.ToString() + "; Area Level: " + areaLevel.ToString() + "; Player Level: " + levels_gained.ToString() + "; AP: " + ap.ToString());

                Globals.Battle.reward_data->get_ap_temp[chr_id] += (uint)Math.Min(999999999, Math.Max(0, ap));
            }
            catch (ArgumentException)
            {
                logger.Info("Area not found for field_name: " + field_name);
            }
        }

        return param_4;
    }

    // AP a character needs to go from this many sphere levels to the next. The game's own formula (FFX.exe 0x384E90,
    // coefficients in ply_rom.bin, the same for all seven characters): flat above 100 levels.
    private static int apForNextLevel(int level)
    {
        return level > 100 ? 22000 : (level * level * level / 50) + 5 * (level + 1);
    }

    // The part of the AP a character keeps at a level in an area: all of it below the area level,
    // then 20% less per level, nothing from 5 levels over. The Calm Lands give half as much again once the limit is reached.
    private static double apShare(int level, int areaLevel, bool calmLands)
    {
        if (areaLevel > level) return 1;

        int    diff  = (level + 1) - areaLevel;
        double share = Math.Max(5 - diff, 0) / 5.0;
        return calmLands ? share * 1.5 : share;
    }

    // How much of `ap` reaches a character with `progress` AP already towards the next level. Each level is paid
    // at the share of that level, so one large reward cannot carry a character past the area's limit.
    private static double cappedAp(int level, double progress, int areaLevel, bool calmLands, double ap)
    {
        // AP waiting may already be worth levels the game has not handed out yet (after a battle, or past 99 unspent levels).
        while (progress >= apForNextLevel(level))
        {
            progress -= apForNextLevel(level);
            level++;
        }

        double kept = 0;
        while (ap > 0)
        {
            double share = apShare(level, areaLevel, calmLands);
            if (share <= 0) break;

            double left_in_level = apForNextLevel(level) - progress; // AP the character still needs for this level
            if (ap * share < left_in_level) return kept + ap * share;

            kept    += left_in_level;
            ap      -= left_in_level / share;
            progress = 0;
            level++;
        }
        return kept;
    }

    // The game stops counting spent sphere levels at 101. A character's level here is spent + available (HMsApUp),
    // and the Sphere Grid reset gives the spent ones back, so both need the real number: count on up to 255, all the byte holds.
    public int h_SpendSphereLevels(int chr_id, int amount)
    {
        PlySave* ply   = &Globals.save_data->ply_saves[chr_id & 0xFF];
        int      spent = ply->slv_spent;

        int result = SpendSphereLevels.chain_from(h_SpendSphereLevels).fnptr!(chr_id, amount);
        if (result == 0) ply->slv_spent = (byte)Math.Min(spent + amount, byte.MaxValue); // 0: the levels were spent
        return result;
    }


    //////STRENGTH FUNCTION
    private int calcStrengthMult(double startingStrength, double damageMultiplier)
    {
        double initialDamage = ((startingStrength * startingStrength * startingStrength) / 32) + 30;
        double newDamage = initialDamage * damageMultiplier;
        int newStrength = (int)Math.Round(Math.Cbrt((newDamage - 30) * 32));
        return newStrength;
    }
    private int likiSinSpawnCounter = 0;
    private int ghyScaleSpawnCounter = 0;

    // =============================================================================
    // CORE HOOKS - Monster Modifications
    // =============================================================================

    // No monster has less Luck than this (the user's rule, 2026-12-05), whatever its row in MonsterStats.cs or the
    // game's file says (86 rows have 1). Luck only counts in the chances to hit and to crit, both ways (StatBuffs.cs).
    private const byte MinMonsterLuck = 10;

    public void doomMonsters(nint param_1, uint chr_id)
    {
        // Invoke original function if available
        MsSetRamChr.chain_from(doomMonsters).fnptr!(param_1, chr_id);

        // Exit if chr_id is invalid
        if (chr_id < 0x14) return;

        Chr* mon = Globals.Battle.monster_characters + (chr_id - 0x14);

        int   file = monsterFile(mon);
        Areas zone = getArea(getFieldName());
        int   hp0  = mon->ram.max_hp;
        byte  str0 = mon->ram.strength, mag0 = mon->ram.magic, agi0 = mon->ram.agility, acc0 = mon->ram.accuracy;

        // MonsterStats.cs: the zone's row of the monster, or its base row.
        MonsterRow? row = monsterRow(file, zone, out MonsterRow? baseRow, out bool zoneRow);
        if (row != null) applyMonsterRow(mon, row, baseRow);
        applyMonsterRules(mon, file, zone);

        // Hard Mode: on top of the table.
        if (HardMode)
        {
            double hardMult   = HardModeMultiplier;
            double hardHpMult = (hardMult - 1) * 0.5 + 1;
            int    hardHp     = (int)(Math.Round(mon->ram.max_hp * hardHpMult / 5) * 5);
            mon->ram.max_hp   = hardHp;
            mon->ram.hp       = hardHp;
            mon->ram.strength = (byte)Math.Clamp(calcStrengthMult(mon->ram.strength, hardMult), 0, 255);
            mon->ram.magic    = (byte)Math.Clamp((int)Math.Sqrt(mon->ram.magic * mon->ram.magic * hardMult), 0, 255);
            mon->ram.agility  = (byte)Math.Clamp((int)Math.Round(mon->ram.agility * (1 + (hardMult / 10))), 0, 255);
            mon->ram.accuracy = (byte)Math.Clamp((int)Math.Round(mon->ram.accuracy * (1 + (hardMult - 1) / 5)), 0, 255);
        }

        if (mon->ram.luck < MinMonsterLuck) mon->ram.luck = MinMonsterLuck;

        string source = row == null ? "not in MonsterStats.cs: the game's stats" : zoneRow ? "its row for the zone" : "its base row: no row for the zone";
        logger.Info($"Monster m{file:D3} {row?.Name} in {zone}, {source}. HP {hp0}->{mon->ram.max_hp}, Str {str0}->{mon->ram.strength}, " +
                    $"Mag {mag0}->{mon->ram.magic}, Agi {agi0}->{mon->ram.agility}, Acc {acc0}->{mon->ram.accuracy}");

        filterMonsterLoot(mon);
        rollElite(mon, chr_id);
    }

    // Monsters whose stats depend on what happened earlier in the battle, on top of their row in MonsterStats.cs.
    private const int MonSin = 113, MonSinspawnEchuilles = 114, MonSinscale = 107; // Sin, on the boat to Kilika
    private const int LikiSinscaleMinStrength = 15; // the last waves of Sinscales keep this Strength (the user, 2026-12-07)
    private const int LikiSinscaleHpStep      = 100; // each wave has this much less HP than the one before (the user, 2026-12-08)
    private const int LikiSinscaleWaves       = 5;   // then no more come: 500, 400, 300, 200, 100 HP (the user, 2026-12-08)
    private static readonly ushort[] LikiSinscaleAp = [6, 5, 4, 3, 2]; // AP of a Sinscale, wave by wave (the user, 2026-12-08)
    private const double LikiSinscaleOverkillAp = 1.5; // overkill AP: the AP above x this, 9, 8, 6, 5, 3 (the game's 3 for 2)
    private const int MonSinspawnGui = 117, MonGuiArm = 161;                        // Mushroom Rock
    private const int MonDefenderX = 229, MonBiranRonso = 134, MonYenkeRonso = 135;

    private void applyMonsterRules(Chr* mon, int file, Areas zone)
    {
        switch (zone, file)
        {
            case (Areas.ShipLiki, MonSin or MonSinspawnEchuilles):
                likiSinSpawnCounter = 0; // a new fight with Sin: its Sinscales start at full strength
                break;

            case (Areas.ShipLiki, MonSinscale):
            {
                // The Sinscales come in waves of 3 (a new wave when the last one is dead). Each wave after the first has
                // 1 Strength less than the one before, from the table's down to LikiSinscaleMinStrength (19, 18 ... 15),
                // and LikiSinscaleHpStep less HP (the table's 500, then 400 ... 100); its AP are LikiSinscaleAp's for
                // the wave (the game's are 2, 3 overkilled). After LikiSinscaleWaves waves no
                // more come (h_BtlOffInit). The counter reaches 3 at the start of the fight: the first three are set
                // twice, with Sin's own reset in between (log 2026-12-07).
                int wave = likiSinSpawnCounter / 3;
                int hp   = Math.Max(mon->ram.max_hp - wave * LikiSinscaleHpStep, LikiSinscaleHpStep);
                mon->ram.max_hp   = hp;
                mon->ram.hp       = hp;
                mon->ram.strength = (byte)Math.Max(mon->ram.strength - wave, Math.Min((int)mon->ram.strength, LikiSinscaleMinStrength));
                if (mon->loot != null)
                {
                    ushort ap = LikiSinscaleAp[Math.Min(wave, LikiSinscaleAp.Length - 1)];
                    mon->loot->ap          = ap;
                    mon->loot->ap_overkill = (ushort)Math.Round(ap * LikiSinscaleOverkillAp, MidpointRounding.AwayFromZero);
                }
                likiSinSpawnCounter += 1;
                break;
            }

            case (Areas.MushroomRock, MonSinspawnGui):
                modifyGhyScale       = true;
                ghyScaleSpawnCounter = 0;
                break;

            case (Areas.MushroomRock, MonGuiArm):
            {
                // Every 2 arms, the next ones have 12.5% less HP (down to 50%).
                double HPNerfAmount = Math.Max(1 - Math.Floor(ghyScaleSpawnCounter / 2.0) * 0.125, 0.5);
                int    hp           = (int)Math.Round(mon->ram.max_hp * HPNerfAmount);
                mon->ram.max_hp = hp;
                mon->ram.hp     = hp;
                ghyScaleSpawnCounter += 1;
                break;
            }

            case (Areas.CalmLands, MonDefenderX):
                mon->ram.status_suffer &= ~StatusPermanentFlags.PROVOKE;
                break;

            case (Areas.MtGagazet, MonBiranRonso or MonYenkeRonso):
                fixRonso = true;
                break;
        }
    }

    // A new wave of Sinscales on the S.S. Liki: when the third of a wave dies, the Sinscale's AI script (m107, entry 3)
    // calls btlOff(0), which asks the battle's event for the next wave. After LikiSinscaleWaves waves that call asks
    // nothing: btlOff's Init takes its argument off the script's stack as always, but finds its busy byte set, so it
    // starts no event and its wait (Exec, 0x3A5680) ends at once — the game's own path when an event is still running.
    // Only while Sin's fin is alive: the battle's end is left as it is.
    private const nint BtlOffBusyAt = 0xD2A8E4; // btlOff's busy byte, set while the event it asked for runs

    private void h_BtlOffInit(nint work, int* storage, int* stack)
    {
        if (!lastLikiSinscaleWaveDone(stack))
        {
            BtlOffInit.chain_from(h_BtlOffInit).fnptr!(work, storage, stack);
            return;
        }
        byte* busy = FhUtil.ptr_at<byte>(BtlOffBusyAt);
        byte  was  = *busy;
        *busy = 1;
        BtlOffInit.chain_from(h_BtlOffInit).fnptr!(work, storage, stack);
        *busy = was;
        logger.Info($"Liki: wave {LikiSinscaleWaves} of Sinscales was the last, no more come");
    }

    // stack: the script's stack (int count, then 20 int values, then their 20 type bytes at +0x54, 1 = int), whose
    // top is btlOff's argument.
    private bool lastLikiSinscaleWaveDone(int* stack)
    {
        if (likiSinSpawnCounter < 3 * LikiSinscaleWaves || getArea(getFieldName()) != Areas.ShipLiki) return false;
        int size = stack[0];
        if (size <= 0 || ((byte*)stack)[0x54 + size - 1] != 1 || stack[size] != 0) return false;

        if (Globals.Battle.monster_characters == null) return false;
        bool finAlive = false;
        for (int slot = 0; slot < MonsterSlots; slot++)
        {
            Chr* mon = Globals.Battle.monster_characters + slot;
            if (mon->ram.hp <= 0) continue;
            int file = monsterFile(mon);
            if (file == MonSinscale) return false; // a Sinscale still alive: not the call of a wave's end
            if (file == MonSin) finAlive = true;
        }
        return finAlive;
    }

    private bool modifyGhyScale = false;
    private bool fixRonso = false;
    private int count = 0;
    const int biranHP = 20000;
    const int yenkeHP = 15000;
    private void post_update(UpdateLoopEventArgs args)
    {
        updateElites();
        clearSphereReachesWholeGrid();
        changeBuffCommands(); // StatBuffs.cs
        classMonsterCommands();
        changeAutoAbilities();
        keepBrotherhood();    // Brotherhood.cs

        if (modifyGhyScale && Globals.Battle.monster_characters is not null)
        {
            for (uint i = 0x14; i < 0x14 + 8; i++)
            {
                Chr* mon = Globals.Battle.monster_characters + (i - 0x14);
                if (mon == null) continue;

                if ((IntPtr)mon == IntPtr.Zero) continue;

                if (mon->ram.max_hp == 6000)
                {
                    modifyGhyScale = false;
                    mon->ram.max_hp = 10000;
                    mon->ram.hp = 10000;
                    mon->ram.strength = 33;
                    mon->ram.agility = 15;

                }
                if (mon->ram.max_hp == 1000)
                {
                    mon->ram.max_hp = 3000;
                    mon->ram.hp = 3000;
                    mon->ram.agility = 22;
                }
                if (mon->ram.hp != mon->ram.max_hp) modifyGhyScale = false;
            }
        }
        else modifyGhyScale = false;

        if (fixRonso && Globals.Battle.monster_characters is not null)
        {
            Chr* biran = Globals.Battle.monster_characters + 0;
            Chr* yenke = Globals.Battle.monster_characters + 1;

            if (biran->ram.max_hp != biranHP || yenke->ram.max_hp != yenkeHP)
            {
                biran->ram.max_hp = biranHP;
                biran->ram.hp = biran->ram.max_hp;
                biran->ram.strength = 35;
                biran->ram.magic = 30;

                yenke->ram.max_hp = yenkeHP;
                yenke->ram.hp = yenke->ram.max_hp;
                yenke->ram.strength = 30;
                yenke->ram.magic = 35;
            }

            // 150 frames, the same window as before (the old loop counted twice per frame up to 300).
            count++;
            if (count >= 150)
            {
                count = 0;
                fixRonso = false;
            }
        }
        else fixRonso = false;

            if (Globals.Battle.monster_characters is not null && Globals.Battle.player_characters is not null)
        {
            //damage limit break for characters
            for (uint i = 0; i < 7; i++)
            {
                Chr* crt = Globals.Battle.player_characters + i;
                if (crt == null) continue;

                if ((IntPtr)crt == IntPtr.Zero) continue;

                crt->ram.auto_ability_effects.has_break_damage_limit = true;
            }

            // Aeon buffs with null safety
            Chr* aeon = Globals.Battle.player_characters + 8;
            if (aeon != null && (IntPtr)aeon != IntPtr.Zero)
            {
                aeon->ram.elem_resist |= ElementFlags.FIRE;
                aeon->ram.elem_resist |= ElementFlags.ICE;
                aeon->ram.elem_resist |= ElementFlags.THUNDER;
                aeon->ram.elem_resist |= ElementFlags.WATER;
            }

            aeon = Globals.Battle.player_characters + 9;
            if (aeon != null && (IntPtr)aeon != IntPtr.Zero)
            {
                aeon->ram.status_suffer_turns_left.protect = 255;
            }

            aeon = Globals.Battle.player_characters + 10;
            if (aeon != null && (IntPtr)aeon != IntPtr.Zero)
            {
                aeon->ram.status_suffer_turns_left.shell = 255;
            }

            aeon = Globals.Battle.player_characters + 11;
            if (aeon != null && (IntPtr)aeon != IntPtr.Zero)
            {
                aeon->ram.status_suffer_turns_left.haste = 255;
            }

            aeon = Globals.Battle.player_characters + 12;
            if (aeon != null && (IntPtr)aeon != IntPtr.Zero)
            {
                aeon->ram.status_suffer_turns_left.regen = 255;
            }
        }
}


public void changeGridNode(int param_1, int node_idx)
{
    if (param_1 == 5) param_1 = 3;
    recordNodeChange(node_idx, param_1);
    ChangeNode.chain_from(changeGridNode).fnptr!(param_1, node_idx);
}

public void battleEnded()
{
    FhCall.FUN_003917d0.chain_from(battleEnded).fnptr!();
    ctbRemainder.Clear(); // ctb.cs: the next battle starts with nothing left over
    if (RestoreFormationOption.On // Settings.cs
        && Globals.Battle.btl->battle_end_type >1 && Globals.Battle.btl->battle_state == 0x21)
    {
        // Btl 0x1FC5 and 0x1FD3: the battle frontline and backline (the old Fahrenheit called them that); alpha12 leaves them unnamed.
        for (int i = 0; i < 3; i++)
            {
                Globals.Battle.btl->__0x1FC5[i] = Globals.save_data->party_frontline[i];
            }
            for (int i = 0; i < 7; i++)
            {
                Globals.Battle.btl->__0x1FD3[i] = Globals.save_data->party_backline[i];
            }
        }

    }

    public void h_MsSetSaveParam(uint chr_id)
    {
        float hpProportion = 1;
        float mpProportion = 1;
        if (chr_id > 7)
        {
            PlySave* aeon = getAeonSave(chr_id);
            float hp = (float)aeon->hp;
            float totHP = (float)aeon->max_hp;
            hpProportion = hp / totHP;

            float mp = (float)aeon->mp;
            float totMP = (float)aeon->max_mp;
            mpProportion = mp / totMP;


        }

        changeAutoAbilities(); // the game reads the +x% of the equipped gear in here
        FhCall.MsSetSaveParam.chain_from(h_MsSetSaveParam).fnptr!(chr_id);
        addFlatStats(chr_id); // the mod's flat stat abilities (NewAbilities.cs)


        if (chr_id > 7)
        {
            PlySave* yuna = &Globals.save_data->ply_saves[PlySaveId.PC_YUNA];
            uint hp = yuna->max_hp - yuna->base_hp;
            uint mp = yuna->max_mp - yuna->base_mp;
            int str = yuna->strength - yuna->base_strength;
            int mag = yuna->magic - yuna->base_magic;
            int def = yuna->defense - yuna->base_defense;
            int mdef = yuna->magic_defense - yuna->base_magic_defense;
            int agi = yuna->agility - yuna->base_agility;
            int acc = yuna->accuracy - yuna->base_accuracy;
            int eva = yuna->evasion - yuna->base_evasion;

            int totalStats = (int)(hp / 100) + (int)(mp / 10) + str + mag + def + mdef + agi + acc + eva;

            PlySave* aeon = getAeonSave(chr_id);

            if (aeon == null)
                return;

            switch (chr_id)
            {
                case 8: // Valefor
                    aeon->max_hp = (uint)(725 + calculateHp(totalStats, hp, 6, 60));
                    aeon->max_mp = (uint)(24 + calculateMp(totalStats, mp, 2, 4));
                    aeon->strength = (byte)(18 + calculateStat(totalStats, str, 12, 8));
                    aeon->defense = (byte)(23 + calculateStat(totalStats, def, 10, 5));
                    aeon->magic = (byte)(21 + calculateStat(totalStats, mag, 20, 10));
                    aeon->magic_defense = (byte)(23 + calculateStat(totalStats, mdef, 30, 10));
                    aeon->agility = (byte)(10 + calculateStat(totalStats, agi, 20, 5));
                    aeon->evasion = (byte)(19 + calculateStat(totalStats, eva, 24, 5));
                    aeon->accuracy = (byte)(11 + calculateStat(totalStats, acc, 20, 20));
                    break;

                case 9: // Ifrit
                    aeon->max_hp = (uint)(857 + calculateHp(totalStats, hp, 5, 85));
                    aeon->max_mp = (uint)(23 + calculateMp(totalStats, mp, 2, 3));
                    aeon->strength = (byte)(19 + calculateStat(totalStats, str, 10, 10));
                    aeon->defense = (byte)(29 + calculateStat(totalStats, def, 10, 17));
                    aeon->magic = (byte)(21 + calculateStat(totalStats, mag, 17, 9));
                    aeon->magic_defense = (byte)(21 + calculateStat(totalStats, mdef, 34, 9));
                    aeon->agility = (byte)(9 + calculateStat(totalStats, agi, 20, 4));
                    aeon->evasion = (byte)(10 + calculateStat(totalStats, eva, 70, 3));
                    aeon->accuracy = (byte)(11 + calculateStat(totalStats, acc, 20, 20));
                    break;

                case 10: // Ixion
                    aeon->max_hp = (uint)(891 + calculateHp(totalStats, hp, 6, 75));
                    aeon->max_mp = (uint)(25 + calculateMp(totalStats, mp, 2, 5));
                    aeon->strength = (byte)(20 + calculateStat(totalStats, str, 10, 9));
                    aeon->defense = (byte)(26 + calculateStat(totalStats, def, 10, 10));
                    aeon->magic = (byte)(20 + calculateStat(totalStats, mag, 14, 9));
                    aeon->magic_defense = (byte)(29 + calculateStat(totalStats, mdef, 30, 13));
                    aeon->agility = (byte)(8 + calculateStat(totalStats, agi, 20, 3));
                    aeon->evasion = (byte)(11 + calculateStat(totalStats, eva, 47, 3));
                    aeon->accuracy = (byte)(12 + calculateStat(totalStats, acc, 20, 25));
                    break;

                case 11: // Shiva
                    aeon->max_hp = (uint)(820 + calculateHp(totalStats, hp, 6, 70));
                    aeon->max_mp = (uint)(26 + calculateMp(totalStats, mp, 2, 7));
                    aeon->strength = (byte)(19 + calculateStat(totalStats, str, 10, 8));
                    aeon->defense = (byte)(17 + calculateStat(totalStats, def, 14, 4));
                    aeon->magic = (byte)(23 + calculateStat(totalStats, mag, 12, 10));
                    aeon->magic_defense = (byte)(24 + calculateStat(totalStats, mdef, 25, 10));
                    aeon->agility = (byte)(14 + calculateStat(totalStats, agi, 23, 10));
                    aeon->evasion = (byte)(32 + calculateStat(totalStats, eva, 44, 10));
                    aeon->accuracy = (byte)(11 + calculateStat(totalStats, acc, 20, 20));
                    break;

                case 12: // Bahamut
                    aeon->max_hp = (uint)(1210 + calculateHp(totalStats, hp, 7, 100));
                    aeon->max_mp = (uint)(35 + calculateMp(totalStats, mp, 2, 5));
                    aeon->strength = (byte)(23 + calculateStat(totalStats, str, 9, 12));
                    aeon->defense = (byte)(27 + calculateStat(totalStats, def, 12, 20));
                    aeon->magic = (byte)(18 + calculateStat(totalStats, mag, 12, 9));
                    aeon->magic_defense = (byte)(28 + calculateStat(totalStats, mdef, 12, 10));
                    aeon->agility = (byte)(10 + calculateStat(totalStats, agi, 20, 5));
                    aeon->evasion = (byte)(20 + calculateStat(totalStats, eva, 40, 5));
                    aeon->accuracy = (byte)(11 + calculateStat(totalStats, acc, 20, 20));
                    break;

                case 13: // Anima
                    aeon->max_hp = (uint)(1410 + calculateHp(totalStats, hp, 8, 120));
                    aeon->max_mp = (uint)(45 + calculateMp(totalStats, mp, 2, 4));
                    aeon->strength = (byte)(33 + calculateStat(totalStats, str, 9, 14));
                    aeon->defense = (byte)(26 + calculateStat(totalStats, def, 10, 10));
                    aeon->magic = (byte)(22 + calculateStat(totalStats, mag, 9, 7));
                    aeon->magic_defense = (byte)(23 + calculateStat(totalStats, mdef, 30, 10));
                    aeon->agility = (byte)(9 + calculateStat(totalStats, agi, 20, 4));
                    aeon->evasion = (byte)(20 + calculateStat(totalStats, eva, 20, 5));
                    aeon->accuracy = (byte)(11 + calculateStat(totalStats, acc, 20, 20));
                    break;

                case 14: // Yojimbo
                    aeon->max_hp = (uint)(1030 + calculateHp(totalStats, hp, 9, 60));
                    aeon->max_mp = calculateMp(totalStats, mp, 0, 0);
                    aeon->strength = (byte)(29 + calculateStat(totalStats, str, 9, 11));
                    aeon->defense = (byte)(25 + calculateStat(totalStats, def, 16, 25));
                    aeon->magic = (byte)(16 + calculateStat(totalStats, mag, 12, 6));
                    aeon->magic_defense = (byte)(23 + calculateStat(totalStats, mdef, 30, 10));
                    aeon->agility = (byte)(9 + calculateStat(totalStats, agi, 20, 4));
                    aeon->evasion = (byte)(59 + calculateStat(totalStats, eva, 20, 18));
                    aeon->accuracy = (byte)(19 + calculateStat(totalStats, acc, 10, 30));
                    break;

                case 15: // Cindy
                    aeon->max_hp = (uint)(2190 + calculateHp(totalStats, hp, 9, 140));
                    aeon->max_mp = (uint)(46 + calculateMp(totalStats, mp, 3, 18));
                    aeon->strength = (byte)(28 + calculateStat(totalStats, str, 12, 11));
                    aeon->defense = (byte)(32 + calculateStat(totalStats, def, 12, 30));
                    aeon->magic = (byte)(21 + calculateStat(totalStats, mag, 30, 10));
                    aeon->magic_defense = (byte)(28 + calculateStat(totalStats, mdef, 12, 10));
                    aeon->agility = (byte)(10 + calculateStat(totalStats, agi, 20, 5));
                    aeon->evasion = (byte)(20 + calculateStat(totalStats, eva, 20, 5));
                    aeon->accuracy = (byte)(11 + calculateStat(totalStats, acc, 20, 20));
                    break;

                case 16: // Sandy
                    aeon->max_hp = (uint)(1790 + calculateHp(totalStats, hp, 8, 100));
                    aeon->max_mp = (uint)(35 + calculateMp(totalStats, mp, 3, 5));
                    aeon->strength = (byte)(42 + calculateStat(totalStats, str, 8, 12));
                    aeon->defense = (byte)(26 + calculateStat(totalStats, def, 12, 18));
                    aeon->magic = (byte)(24 + calculateStat(totalStats, mag, 20, 11));
                    aeon->magic_defense = (byte)(28 + calculateStat(totalStats, mdef, 12, 10));
                    aeon->agility = (byte)(10 + calculateStat(totalStats, agi, 20, 5));
                    aeon->evasion = (byte)(17 + calculateStat(totalStats, eva, 20, 4));
                    aeon->accuracy = (byte)(13 + calculateStat(totalStats, acc, 20, 27));
                    break;

                case 17: // Mindy
                    aeon->max_hp = (uint)(1237 + calculateHp(totalStats, hp, 5, 75));
                    aeon->max_mp = (uint)(58 + calculateMp(totalStats, mp, 4, 2));
                    aeon->strength = (byte)(23 + calculateStat(totalStats, str, 10, 10));
                    aeon->defense = (byte)(24 + calculateStat(totalStats, def, 12, 14));
                    aeon->magic = (byte)(28 + calculateStat(totalStats, mag, 20, 13));
                    aeon->magic_defense = (byte)(28 + calculateStat(totalStats, mdef, 12, 10));
                    aeon->agility = (byte)(12 + calculateStat(totalStats, agi, 20, 7));
                    aeon->evasion = (byte)(23 + calculateStat(totalStats, eva, 20, 6));
                    aeon->accuracy = (byte)(12 + calculateStat(totalStats, acc, 20, 24));
                    break;

            }
            
            aeon->agility = (byte)Math.Clamp(Math.Round(aeon->agility * 1.8), 0, 255);

            aeon->hp = (uint)MathF.Round(aeon->max_hp * hpProportion);
            aeon->mp = (uint)MathF.Round(aeon->max_mp * mpProportion);
        }

    }

    private unsafe PlySave* getAeonSave(uint chr_id)
    {
        return chr_id switch
        {
            8 => &Globals.save_data->ply_saves[PlySaveId.PC_VALEFOR],
            9 => &Globals.save_data->ply_saves[PlySaveId.PC_IFRIT],
            10 => &Globals.save_data->ply_saves[PlySaveId.PC_IXION],
            11 => &Globals.save_data->ply_saves[PlySaveId.PC_SHIVA],
            12 => &Globals.save_data->ply_saves[PlySaveId.PC_BAHAMUT],
            13 => &Globals.save_data->ply_saves[PlySaveId.PC_ANIMA],
            14 => &Globals.save_data->ply_saves[PlySaveId.PC_YOJIMBO],
            15 => &Globals.save_data->ply_saves[PlySaveId.PC_MAGUS1],
            16 => &Globals.save_data->ply_saves[PlySaveId.PC_MAGUS2],
            17 => &Globals.save_data->ply_saves[PlySaveId.PC_MAGUS3],
            _ => null,
        };
    }

    private static uint calculateHp(int totalStats, uint baseStat, int a, int b)
    {
        int total = 0;
        total += totalStats * a * 2;

        int baseDivided = (int)Math.Floor(baseStat / 100f);
        total += b * baseDivided * 2;

        uint returnValue = (uint)Math.Clamp(total, 0, 99999);
        return returnValue;
    }

    private static uint calculateMp(int totalStats, uint baseStat, int a, int b)
    {
        int total = 0;
        total += totalStats * a / 10;


        int baseDivided = (int)Math.Floor(baseStat / 100f);
        total += b * baseDivided;

        uint returnValue = (uint)Math.Clamp(total, 0, 9999);
        return returnValue;
    }

    private static byte calculateStat(int totalStats, int baseStat, int a, int b)
    {
        int total = 0;
        total += totalStats / a * 2;

        int baseDivided = (int)Math.Floor(baseStat / 20f);
        total += b * baseDivided;

        byte returnValue = (byte)Math.Clamp(total, 0, 255);
        return returnValue;
    }

    public uint h_MsCalcDamageCommand(Chr* param_1, Chr* target, PCommand* command, nint dmg_formula, int power, byte target_status__0x606, int targetted_stat, int should_vary, uint* param_9, uint* param_10, int dmg)
    {
        // StatBuffs.cs: the game's formulas run without Cheer and Focus (their stacks at 0 for this call); the mod's come after.
        // The game also calls this with no command (0x38D7AC, setting a fighter up at the start of a battle).
        bool  fighters      = param_1 != null && target != null;
        byte  attackerCheer = 0, targetCheer = 0, attackerFocus = 0, targetFocus = 0;
        if (fighters)
        {
            attackerCheer = param_1->ram.cheer_stacks; targetCheer = target->ram.cheer_stacks;
            attackerFocus = param_1->ram.focus_stacks; targetFocus = target->ram.focus_stacks;
            param_1->ram.cheer_stacks = 0; param_1->ram.focus_stacks = 0;
            target->ram.cheer_stacks  = 0; target->ram.focus_stacks  = 0;
        }
        // The party's Defense / Magic Def: the game's formula runs with it at 0, the mod's reduction comes after.
        byte* defenseStat = fighters ? partyDefenseStat(target, dmg_formula) : null;
        byte  defense     = defenseStat != null ? *defenseStat : (byte)0;
        if (defenseStat != null) *defenseStat = 0;
        uint result;
        try     { result = MsCalcDamageCommand.chain_from(h_MsCalcDamageCommand).fnptr!(param_1, target, command, dmg_formula, power, target_status__0x606, targetted_stat, should_vary, param_9, param_10, dmg); }
        finally
        {
            if (fighters)
            {
                param_1->ram.cheer_stacks = attackerCheer; param_1->ram.focus_stacks = attackerFocus;
                target->ram.cheer_stacks  = targetCheer;   target->ram.focus_stacks  = targetFocus;
            }
            if (defenseStat != null) *defenseStat = defense;
        }
        if (dmg_formula == 13) return result;

        if (defenseStat != null)
        {
            int   used    = defenseInUse(defense, dmg_formula, command, target_status__0x606);
            uint* written = dmg_formula == PhysicalFormula ? param_9 : param_10;
            if (written != null) *written = (uint)used; // what the game would have written there
            result = unchecked((uint)(int)Math.Round(unchecked((int)result) * NewDefFormulaReduction(used))); // a heal comes negative
        }

        if (target->id < 18)
        {
            if (dmg_formula == 7 && result > 4000000000 && power==8)
            {
                float mag = (float)param_1->ram.magic;
                float oldHeal = mag + power;
                double newHeal = (Math.Pow(mag, 2) / 6f + power) / 2f;

                uint heal = unchecked((uint)(4294967296UL - result));
                heal = (uint)Math.Round(heal / oldHeal * newHeal);

                result = unchecked((uint)(4294967296UL - heal));

            }
            if (dmg_formula == 15)
            {
                result /= 2;
            }
        }
        result = applyEliteDamage(param_1, result);
        result = applyStatBuffs(param_1, target, command, dmg_formula, result); // StatBuffs.cs
        result = modAbilityDamage(param_1, target, command, targetted_stat, param_9, result); // NewAbilities.cs
        if (PlaytestLog) logPartyHit(param_1, target, command, (int)dmg_formula, power, targetted_stat, param_9, result); // PlaytestLog.cs
        return result;
    }

    // Damage to the party (chr id < 18: characters and aeons) from formula 1 (Strength against Defense) and 3 (Magic
    // against Magic Def): the stat works by the mod's formula, damage x 0.9875^stat (NewDefFormulaReduction), in
    // place of the game's x ((stat - 280.4)^2 / 110 + 16) / 730. The game's formula runs with the stat at 0, which
    // leaves the damage whole: it reads the stat once, at the start (FFX.exe 0x389C18). Attacks on monsters keep the
    // game's formula.
    private const int PhysicalFormula = 1, MagicalFormula = 3;

    private static byte* partyDefenseStat(Chr* target, nint dmg_formula) =>
        target->id >= 18                  ? null
      : dmg_formula == PhysicalFormula    ? &target->ram.defense
      : dmg_formula == MagicalFormula     ? &target->ram.magic_defense
      : null;

    // The stat as the game would use it: 0 under Armor Break (Defense) or Mental Break (Magic Def), for a command
    // that damages HP (FFX.exe 0x389C64).
    private static int defenseInUse(byte stat, nint dmg_formula, PCommand* command, byte target_status)
    {
        StatusPermanentFlags broken = dmg_formula == PhysicalFormula ? StatusPermanentFlags.ARMOR_BREAK : StatusPermanentFlags.MENTAL_BREAK;
        return command != null && command->command.damages_hp && (target_status & (int)broken) != 0 ? 0 : stat;
    }

    public float NewDefFormulaReduction(int defense)
    {
        float def = (float)defense;
        float reduction = (float)Math.Pow(0.9875f, def);
        return reduction;
        
    }


}
