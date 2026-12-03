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

    private double getAreaMultiplier(Areas area)
    {
        return area switch
        {
            Areas.Luca => 3,
            Areas.MiihenHighroad => 3,
            Areas.MushroomRock => 4,
            Areas.Moonflow => 4,
            Areas.ThunderPlains => 4,
            Areas.MacalaniaForest => 5,
            Areas.MacalaniaLake => 6,
            Areas.MacalaniaTemple => 6,
            Areas.Bikanel => 7,
            Areas.AlBhedHome => 7,
            Areas.TestToriyama => 7,
            Areas.Airship => 7,
            Areas.Bevelle => 8,
            Areas.BevelleTemple => 8,
            Areas.CalmLands => 9,
            Areas.RemiemTemple => 9,
            Areas.MtGagazet => 5,
            Areas.ZanarkandRuins => 5,
            Areas.ZanarkandDome => 5,
            Areas.SinBattle => 5,
            Areas.InsideSin => 5,
            Areas.OmegaRuins => 5,
            Areas.BattleSim => 2,
            _ => 2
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

        if (chr_id == 0)
        {
            currentPlySave->base_defense = 26;
            currentPlySave->base_magic_defense = 20;
        }
        if (chr_id == 1)
        {
            currentPlySave->base_mp = 44;
            currentPlySave->base_defense = 20;
            currentPlySave->base_magic_defense = 26;
        }
        if (chr_id == 2)
        {
            currentPlySave->base_defense = 36;
            currentPlySave->base_magic_defense = 18;
        }
        if (chr_id == 3)
        {
            currentPlySave->base_hp = 744;
            currentPlySave->base_mp = 38;
            currentPlySave->base_strength = 18;
            currentPlySave->base_defense = 28;
            currentPlySave->base_magic_defense = 28;
        }
        if (chr_id == 4)
        {
            currentPlySave->base_defense = 24;
            currentPlySave->base_magic_defense = 24;
        }
        if (chr_id == 5)
        {
            currentPlySave->base_mp = 52;
            currentPlySave->base_defense = 12;
            currentPlySave->base_magic_defense = 32;
        }
        if (chr_id == 6)
        {
            if (currentPlySave->base_defense == 8) currentPlySave->slv_spent = 12; //set base level to 12 instead of 25, only the first time
            currentPlySave->base_defense = 20;
            currentPlySave->base_magic_defense = 20;
        }


        Areas currentArea = getArea(field_name);
        int areaLevel = areaApValues[currentArea];
        if (HardMode){
            //areaLevel = (int)(areaLevel * ((HardModeMultiplier - 1) * 0.4f + 1f));
        }
        if (currentPlySave->joined || areaLevel >= 30)
        {
            Globals.Battle.reward_data->in_battle[chr_id] = true;
            Globals.Battle.reward_data->shared_ap[chr_id] = true;
            try
            {

                //CHANGE AP

                double ap = baseAP;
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
    // LOOT HELPERS
    // =============================================================================

    public unsafe void setMonsterLoot(Chr* mon, ushort itemID, byte quantity)
    {
        // Ensure the loot pointer is not null
        if (mon->loot != null)
        {
            ChrLoot* loot = mon->loot;

            // Set all item and quantity fields
            loot->item_loot.item_primary_common = itemID;
            loot->item_loot.item_primary_rare = itemID;
            loot->item_loot.item_secondary_common = itemID;
            loot->item_loot.item_secondary_rare = itemID;
            loot->item_loot.amount_primary_common = quantity;
            loot->item_loot.amount_primary_rare = quantity;
            loot->item_loot.amount_secondary_common = quantity;
            loot->item_loot.amount_secondary_rare = quantity;
            //same for overkill
            loot->item_loot_overkill.item_primary_common = itemID;
            loot->item_loot_overkill.item_primary_rare = itemID;
            loot->item_loot_overkill.item_secondary_common = itemID;
            loot->item_loot_overkill.item_secondary_rare = itemID;
            loot->item_loot_overkill.amount_primary_common = quantity;
            loot->item_loot_overkill.amount_primary_rare = quantity;
            loot->item_loot_overkill.amount_secondary_common = quantity;
            loot->item_loot_overkill.amount_secondary_rare = quantity;

            // Optionally log the changes
            logger.Info($"Set loot for monster to item ID {itemID} with quantity {quantity}");
        }
        else
        {
            logger.Error("Loot pointer is null, cannot set loot.");
        }
    }

    // =============================================================================
    // CORE HOOKS - Monster Modifications
    // =============================================================================

    public void doomMonsters(nint param_1, uint chr_id)
    {
        // Invoke original function if available
        MsSetRamChr.chain_from(doomMonsters).fnptr!(param_1, chr_id);

        // Exit if chr_id is invalid
        if (chr_id < 0x14) return;

        Chr* mon = Globals.Battle.monster_characters + (chr_id - 0x14);

        // Get area info using helpers
        Areas currentArea = getArea(getFieldName());
        string area = currentArea.ToString();
        double mult = getAreaMultiplier(currentArea);

        //change HP
        double baseHP = mon->ram.max_hp;
        if (area == "TestToriyama") //fix, as it's also in albhed base
        {
            if (baseHP == 700 || baseHP == 1000 || baseHP == 1500 || baseHP == 1950 || baseHP == 2750 || baseHP == 5800 || baseHP == 6000 || baseHP == 9400 || baseHP == 9800 || baseHP == 27000 || baseHP == 64000)
            {
                mult += 2;
            }
        }

        //change strength
        double baseStr = mon->ram.strength;
        double str = calcStrengthMult(baseStr, mult);

        double hpMult = (mult - 1) * 0.5 + 1;
        double hp = Math.Round(baseHP * hpMult / 5) * 5;
        if (baseHP < 5) hp = baseHP;


        //CHANGE MAGIC
        double baseMagic = mon->ram.magic;
        double magic = (int)Math.Sqrt(baseMagic * baseMagic * mult); //doubles magic damage, due to spell power not in the calculation, will be noticeably weaker early

        //CHANGE AGILITY
        double baseAgility = mon->ram.agility;
        double agility = (int)Math.Round(baseAgility * (1 + (mult / 10)));

        //increase accuracy
        double baseAccuracy = mon->ram.accuracy;
        double accuracy = (int)Math.Round(baseAccuracy * (1 + (mult - 1) / 5));

        if (area == "MtGagazet" || area == "ZanarkandRuins" || area == "SinBattle" || area == "InsideSin" || area == "OmegaRuins")
        {
            mult *= 2;
            agility = (int)Math.Round(baseAgility * (1 + (mult / 10)));
            accuracy = (int)Math.Round(baseAccuracy * (1 + (mult - 1) / 5));
            mult *= 0.5;
        }

        ////////////
        ///BOSSES///
        ////////////


        //TROS BOSS, water resistance
        if (baseHP == 2200 && area == "CidShip")
        {
            hp = baseHP * 2.0;
            str = calcStrengthMult(str, 1.5);
            mon->ram.elem_resist |= ElementFlags.WATER;
        }

        //KIMAHRI BOSS 
        if (baseHP == 750 && area == "Besaid")
        {
            hp = baseHP * 2.0;
        }

        //SIN FIGHT (SHIP LIKI)
        if (baseHP == 2000 && area == "ShipLiki")
        {
            likiSinSpawnCounter = 0; //needed to correctly reset spawn numbers
        }
        if (baseHP == 200 && area == "ShipLiki") //spawns
        {
            double nerfAmount = Math.Max(1 - Math.Floor(likiSinSpawnCounter / 3.0) * 0.2, 0.25);
            double HPNerfAmount = Math.Max(1 - Math.Floor(likiSinSpawnCounter / 3.0) * 0.125, 0.5);
            hp = baseHP * 2.0 * HPNerfAmount;
            str = calcStrengthMult(baseStr, nerfAmount);
            likiSinSpawnCounter += 1;
        }

        //OCHU FIGHT
        if (baseHP == 4649 && area == "Kilika")
        {
            setMonsterLoot(mon, 0x0204A, 3); //change to fortune sphere
            str = calcStrengthMult(baseStr, 3.5);
            agility = baseAgility * 6.0;
        }

        //GUNO FIGHT
        if (baseHP == 450 && area == "Kilika") //tentacles
        {
            hp = baseHP * 3.0;
            str = calcStrengthMult(baseStr, 3);
            agility = baseAgility * 1.5;
            accuracy = baseAccuracy * 2.0;
        }
        if (baseHP == 3000 && area == "Kilika") //body
        {
            hp = baseHP * 2.0;
            str = calcStrengthMult(baseStr, 3);
            magic = (int)Math.Sqrt(baseMagic * baseMagic * 5);
            agility = baseAgility * 2.5;
        }

        //ALBHED BALL SHOOTER
        if (baseHP == 6000 && area == "CidShip")
        {
            hp = baseHP * 1.5;
            str = calcStrengthMult(baseStr, 2.5);
            agility = (int)Math.Round(12 * 1.5);
        }

        //AURON FIGHT
        if (baseHP == 255 && area == "Luca")
        {
            hp = baseHP * 1.5;
            str = calcStrengthMult(baseStr, 1.5);
        }
        //AURON FIGHT 2
        if (baseHP == 1800 && area == "Luca")
        {
            str = calcStrengthMult(baseStr, 2);
        }

        //bikorn
        if (baseHP == 1875 && area == "MiihenHighroad")
        {
            hp = baseHP * 1.5;
        }
        //piros
        if (baseHP == 850 && area == "MiihenHighroad")
        {
            hp = baseHP * 1.5;
        }
        //belgemine
        if (baseHP == 8000 && area == "MiihenHighroad")
        {
            hp = baseHP;
            str = calcStrengthMult(baseStr, 1);
            agility = baseAgility * 1.5;
        }
        //chokobo eater
        if (baseHP == 10000 && area == "MiihenHighroad")
        {
            hp = baseHP * 2.0;
            str = calcStrengthMult(baseStr, 3);
            agility = baseAgility * 3.0;
        }

        if (baseHP <= 275 && area == "MushroomRock")
        {
            hp = hp * 1.5;
        }

        //Ghy scale
        if (baseHP == 12000 && area == "MushroomRock")
        {
            modifyGhyScale = true;
            ghyScaleSpawnCounter = 0;
            hp = baseHP * 2.0;
            str = calcStrengthMult(baseStr, 3);
            agility = baseAgility * 3;
        }
        //head
        if (baseHP == 4000 && area == "MushroomRock")
        {
            hp = baseHP * 2.0;

            agility = baseAgility * 3;
        }
        //arms
        if (baseHP == 800 && area == "MushroomRock")
        {
            double HPNerfAmount = Math.Max(1 - Math.Floor(ghyScaleSpawnCounter / 2.0) * 0.125, 0.5);
            hp = baseHP * 3.0 * HPNerfAmount;
            ghyScaleSpawnCounter += 1;
        }

        //hp change in moonflow
        if (baseHP <= 600 && area == "Moonflow")
        {
            hp *= 2;
            str = calcStrengthMult(baseStr, mult * 1.5);
        }

        //ochu change in moonflow
        if (baseHP == 7200 && area == "Moonflow")
        {
            hp = baseHP;
            agility = baseAgility * 3.0;
            str = calcStrengthMult(baseStr, mult * 1.5);
        }
        //ixion nerf
        if (baseHP == 6000 && area == "Moonflow")
        {
            hp = baseHP * 2;
            str = baseStr;
            magic = baseMagic;
        }
        //boss nerf
        if (baseHP == 4000 && area == "Moonflow")
        {
            hp = baseHP * 3;
            agility *= 3.0;
        }


        //thunder plains tuning
        if (baseHP == 3600 && area == "ThunderPlains")
        {
            hp = baseHP * 3;
            agility *= 3.0;
        }

        //thunder plains tuning for weaks
        if (baseHP < 600 && area == "ThunderPlains")
        {
            hp *= 2;
        }

        //thunder plains tuning for weaks
        if (baseHP < 600 && area == "MacalaniaForest")
        {
            hp *= 1.5;
        }

        //MacalaniaForest for strong
        if (baseHP >= 2700 && area == "MacalaniaForest")
        {
            hp = baseHP * 2;
        }

        //MacalaniaForest sphere boss
        if (baseHP >= 12000 && area == "MacalaniaForest")
        {
            hp = baseHP * 2.5;
            str = calcStrengthMult(baseStr, 8);
            agility = baseAgility * 2.5;
            magic = magic = (int)Math.Sqrt(baseMagic * baseMagic * mult * 2);
        }

        //MacalaniaLake tuning for weaks
        if (baseHP <= 710 && area == "MacalaniaLake")
        {
            hp *= 1.5;
        }

        //MacalaniaLake tuning for strong
        if (baseHP == 18000 && area == "MacalaniaLake")
        {
            hp = baseHP * 2;
        }

        //MacalaniaLake albhed boss
        if (baseHP == 16000 && area == "MacalaniaLake")
        {
            str = calcStrengthMult(baseStr, mult / 2);
            agility = baseAgility * 3;
        }

        //Seymour fight
        //Seymour
        if (baseHP == 6000 && area == "MacalaniaTemple")
        {
            hp *= 1.5;
            agility *= 3;
        }
        //Guards
        if (baseHP == 2000 && area == "MacalaniaTemple")
        {
            hp *= 2;
            agility *= 1.5;
        }
        //Anima
        if (baseHP == 18000 && area == "MacalaniaTemple")
        {
            agility *= 3;
        }
        //Bikanel
        //Bikanel tuning for weaks
        if (baseHP <= 710 && area == "Bikanel")
        {
            hp *= 1.5;
        }

        //Bikanel tuning for strong
        if (baseHP >= 12000 && area == "Bikanel")
        {
            hp = baseHP * 2;
        }
        //Bikanel tuning for strong
        if (baseHP >= 18000 && area == "Bikanel")
        {
            hp = baseHP * 2;
            str = calcStrengthMult(baseStr, mult / 2);
        }

        //bevelle nerf
        if (baseHP >= 4200 && area == "BevelleTemple")
        {
            agility *= 0.75f;
            str = calcStrengthMult(baseStr, mult * 0.7);
        }
        if (baseHP >= 2700 && area == "BevelleTemple")
        {
            magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 2);
        }

        //AEON BATTLE
        if (area == "BevelleTemple")
        {
            if (baseHP == BossHpAeonValefor || baseHP == BossHpAeonIfrit || baseHP == BossHpAeonIxion)
            {
                //hp = baseHP * 2;
                agility *= 2;
                str = calcStrengthMult(baseStr, mult * 1.5);
                magic = (int)Math.Sqrt(baseMagic * baseMagic * mult * 1.5);
                if (baseHP == 12000) str = calcStrengthMult(baseStr, mult * 2);
            }
        }

        if (area == "Bevelle")
        {
            if (baseHP == 3000 || baseHP == 4500)
            {
                str = calcStrengthMult(baseStr, mult / 3);
                hp = baseHP * 2;
            }
            if (baseHP == 4200)
            {
                str = calcStrengthMult(baseStr, mult * 0.7);
                magic = magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 3);
            }
            if (baseHP == 2700)
            {
                str = calcStrengthMult(baseStr, mult / 3);
                magic = magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 3);
            }
            if (baseHP == 36000) //seymour
            {
                magic = magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 2.5);
            }
        }

        if (area == "CalmLands" || area == "TestToriyama")
        {


            str = calcStrengthMult(baseStr, mult / 2);
            magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 2.5);
            if (baseHP < 2000) hp = baseHP * hpMult * 1.5;



            if (baseHP == 5800) magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 5);
            if (baseHP == 6000) //cats
            {
                magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 2);
                hp = baseHP * (hpMult + 1) / 2;
            }
            if (baseHP == 9400) //yeti
            {
                str = calcStrengthMult(baseStr, mult / 2);
                hp = baseHP * (hpMult + 1) / 2;
            }
            if (baseHP == 9800) //chimera
            {
                str = calcStrengthMult(baseStr, mult / 2.5);
                hp = baseHP * (hpMult + 1) / 2;
            }
            if (baseHP == 64000) //boss
            {
                str = calcStrengthMult(baseStr, mult * 0.3);
                mon->ram.status_suffer &= ~StatusPermanentFlags.PROVOKE;
                hp *= 0.5;
            }
            if (baseHP == 15000) //shiva
            {
                hp = baseHP * 3;
                str = calcStrengthMult(baseStr, mult);
                magic = (int)Math.Sqrt(baseMagic * baseMagic * mult);
                accuracy = 30;
                agility *= 2;
            }
            if (baseHP == 9999) //shiva
            {
                hp *= 0.6;
            }

        }
        //seymour
        if (area == "MtGagazet")
        {
            if (baseHP == 70000)
            {
                //str = calcStrengthMult(baseStr, mult / 2);
                //magic = (int)Math.Sqrt(baseMagic * baseMagic * mult / 2);
                //hp *= 1;
            }
            if (baseHP == 9999)
            {
                fixRonso = true;
            }
        }
        if (area == "InsideSin")
        {
            if (baseHP == 80000) hp *= 2;
            if (baseHP == 95000)
            {
                str = calcStrengthMult(baseStr, mult * 0.75f);
                magic = (int)Math.Sqrt(baseMagic * baseMagic * mult * 0.75);
            }
            if (baseHP == 80000) magic = (int)Math.Sqrt(baseMagic * baseMagic * mult * 0.4);
            if (baseHP == 60000)
            {
                str = calcStrengthMult(baseStr, mult * 0.65f);
                magic = (int)Math.Sqrt(baseMagic * baseMagic * mult * 0.65);
            }

        }
//report changes
        logger.Info("Area:" + area);
        logger.Info("HP:" + baseHP + "->" + hp);
        logger.Info("Str:" + baseStr + "->" + str);
        logger.Info("Mag:" + baseMagic + "->" + magic);
        logger.Info("Agi:" + baseAgility + "->" + agility);
        logger.Info("Acc:" + baseAccuracy + "->" + accuracy);
        // Apply hard mode multiplier to all calculated stats
        if (HardMode)
        {
            double hardMult = HardModeMultiplier;
            double hardHpMult = (hardMult - 1) * 0.5 + 1;
            hp = Math.Round(hp * hardHpMult / 5) * 5;
            str = calcStrengthMult(str, hardMult);
            magic = (int)Math.Sqrt(magic * magic * hardMult);
            agility = (int)Math.Round(agility * (1 + (hardMult / 10)));
            accuracy = (int)Math.Round(accuracy * (1 + (hardMult - 1) / 5));
        }

        //convert to bytes and uint
        int hpUint = (int)Math.Round(hp);
        byte strByte = (byte)Math.Max(0, Math.Min(255, str));
        byte magicByte = (byte)Math.Max(0, Math.Min(255, magic));
        byte agilityByte = (byte)Math.Max(0, Math.Min(255, agility));
        byte accuracyByte = (byte)Math.Max(0, Math.Min(255, accuracy));

        //apply changes
        mon->ram.max_hp = hpUint;
        mon->ram.hp = hpUint;
        mon->ram.strength = strByte;
        mon->ram.agility = agilityByte;
        mon->ram.magic = magicByte;
        mon->ram.accuracy = accuracyByte;

        //report changes
        logger.Info("Area:" + area);
        logger.Info("HP:" + baseHP + "->" + hp);
        logger.Info("Str:" + baseStr + "->" + str);
        logger.Info("Mag:" + baseMagic + "->" + magic);
        logger.Info("Agi:" + baseAgility + "->" + agility);
        logger.Info("Acc:" + baseAccuracy + "->" + accuracy);

        //AGILITY FIX TO ACTUALLY WORK
        //byte tick_speed = MsGetRomCTBcountDelegate(mon->agility);
        //mon->max_ctb = 2;
        //mon->ctb = 2;

        filterMonsterLoot(mon);
        rollElite(mon, chr_id);
    }

    //required for agility
    //public byte MsGetRomCTBcountDelegate(int agility)
    //    => Marshal.GetDelegateForFunctionPointer<MsGetRomCTBcount>(FhUtil.get_mbase_or_throw() + 0x390A10)(agility);



    private bool modifyGhyScale = false;
    private bool fixRonso = false;
    private int count = 0;
    const int biranHP = 20000;
    const int yenkeHP = 15000;
    private void post_update(UpdateLoopEventArgs args)
    {
        updateElites();
        clearSphereReachesWholeGrid();
        changeAutoAbilities();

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
            for (uint i = 0; i < 8; i++)
            {
                Chr* crt = Globals.Battle.player_characters + i;
                if (crt == null) continue;

                if ((IntPtr)crt == IntPtr.Zero) continue;

                //limit buff duration
                crt->ram.status_suffer_turns_left.haste = Math.Min(crt->ram.status_suffer_turns_left.haste, (byte)5);
                crt->ram.status_suffer_turns_left.nul_tide = Math.Min(crt->ram.status_suffer_turns_left.nul_tide, (byte)5);
                crt->ram.status_suffer_turns_left.nul_shock = Math.Min(crt->ram.status_suffer_turns_left.nul_shock, (byte)5);
                crt->ram.status_suffer_turns_left.nul_blaze = Math.Min(crt->ram.status_suffer_turns_left.nul_blaze, (byte)5);
                crt->ram.status_suffer_turns_left.nul_frost = Math.Min(crt->ram.status_suffer_turns_left.nul_frost, (byte)5);
                crt->ram.status_suffer_turns_left.shell = Math.Min(crt->ram.status_suffer_turns_left.shell, (byte)10);
                crt->ram.status_suffer_turns_left.protect = Math.Min(crt->ram.status_suffer_turns_left.protect, (byte)10);
                crt->ram.status_suffer_turns_left.reflect = Math.Min(crt->ram.status_suffer_turns_left.reflect, (byte)10);
            }

            for (uint i = 0x14; i < 0x14 + 8; i++)
            {
                Chr* mon = Globals.Battle.monster_characters + (i - 0x14);
                if (mon == null) continue;

                if ((IntPtr)mon == IntPtr.Zero) continue;

                //limit slow duration
                mon->ram.status_suffer_turns_left.slow = Math.Min(mon->ram.status_suffer_turns_left.slow, (byte)3);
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
                //aeon->status_suffer_turns_left.reflect = 255;
                aeon->ram.status_suffer_turns_left.regen = 255;
            }
        }

        /*
        if (Globals.Battle.monster_characters is null && Globals.Battle.player_characters is null && restorePartyFormation == true)
        {
            for (int i = 0; i < 10; i++)
            {
                Globals.save_data->party_order[i] = partyFormation[i];
            }
            restorePartyFormation = false;
        }
        */

}


public void changeGridNode(int param_1, int node_idx)
{

    logger.Info("grid");
    logger.Info(param_1.ToString() + "  " + node_idx.ToString());
    //if (param_1 >= 5 && param_1 <= 33) param_1 -= 2;
    //if (param_1 == 35) param_1 -= 1;
    //if (param_1 == 36) param_1 += 2;
    if (param_1 == 5) param_1 = 3;
    recordNodeChange(node_idx, param_1);
    ChangeNode.chain_from(changeGridNode).fnptr!(param_1, node_idx);

    logger.Info("grid end");

}

public void calcCharStats()
{
    logger.Info("before char stats");
    FhCall.eiAbmParaGet.chain_from(calcCharStats).fnptr!();
    logger.Info("after char stats");
}

public void battleStarted(uint param_1, int field_idx, int groud_idc, int formation_idx)
{
    logger.Info("before battle start");
    FhCall.MsBattleExe.chain_from(battleStarted).fnptr!(param_1, field_idx, groud_idc, formation_idx);
    logger.Info("after battle start");
}

public Dictionary<int, byte> partyFormation = new Dictionary<int, byte>();
bool restorePartyFormation = false;

public void battleEnded()
{
    FhCall.FUN_003917d0.chain_from(battleEnded).fnptr!();
    ctbRemainder.Clear(); // ctb.cs: the next battle starts with nothing left over
    if (Globals.Battle.btl->battle_end_type >1 && Globals.Battle.btl->battle_state == 0x21)
    {
        /*
        for (int i = 0; i < 10; i++)
        {
            partyFormation[i] = Globals.save_data->party_order[i];
            if (Globals.save_data->party_order[i] != 255) logger.Info("SLOT 10 IS NOT EMPTY!!");
        }
        restorePartyFormation = true;
        */

        // Btl 0x1FC5 and 0x1FD3: the battle frontline and backline (the old Fahrenheit called them that); alpha12 leaves them unnamed.
        for (int i = 0; i < 3; i++)
            {
                Globals.Battle.btl->__0x1FC5[i] = Globals.save_data->party_frontline[i];
                logger.Info(Globals.Battle.btl->__0x1FC5[i].ToString());
            }
            for (int i = 0; i < 7; i++)
            {
                Globals.Battle.btl->__0x1FD3[i] = Globals.save_data->party_backline[i];
                logger.Info(Globals.Battle.btl->__0x1FD3[i].ToString());
                if (Globals.save_data->party_backline[6] != 255) logger.Info("SLOT 10 IS NOT EMPTY!!");
            }
            logger.Info("reverted formation");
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
        uint result = MsCalcDamageCommand.chain_from(h_MsCalcDamageCommand).fnptr!(param_1, target, command, dmg_formula, power, target_status__0x606, targetted_stat, should_vary, param_9, param_10, dmg);
        if (dmg_formula == 13) return result;
        if (result != 0)
        {
            string txt = dmg_formula.ToString() + "   " + power.ToString() + "   " + target_status__0x606.ToString() + "   " + targetted_stat.ToString() + "   " + should_vary.ToString() + "   " + dmg.ToString() + "   " + result.ToString();
            logger.Info(txt);
        }

        if (param_1->id >= 18)
        {
            // Use helpers for area info
            Areas currentArea = getArea(getFieldName());
            double mult = getAreaMultiplier(currentArea);
            //commented as extra damage is done already by increasing STR/MAG
            //result = (result * (uint)mult);
        }

        if (target->id < 18)
        {

            if (dmg_formula == 1)
            {
                int def = target->ram.defense;
                float oldDef = OldDefFormulaReduction(def);
                float newDef = NewDefFormulaReduction(def);
                result = (uint)Math.Round(result / oldDef * newDef);
            }
            if (dmg_formula == 3)
            {
                int def = target->ram.magic_defense;
                float oldDef = OldDefFormulaReduction(def);
                float newDef = NewDefFormulaReduction(def);
                result = (uint)Math.Round(result / oldDef * newDef);
            }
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
        //logger.Info(result.ToString());
        return result;
    }

    public float OldDefFormulaReduction(int defense)
    {
        float def = (float)defense;
        float reduction = (float)((Math.Pow(def - 280.4f, 2) / 100f) + 16f) / 730f;
        return reduction;
    }

    public float NewDefFormulaReduction(int defense)
    {
        float def = (float)defense;
        float reduction = (float)Math.Pow(0.9875f, def);
        return reduction;
        
    }


}
