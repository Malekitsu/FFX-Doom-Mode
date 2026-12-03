using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// The gear monsters drop, by tier. A monster drops a tier drawn from its zone's weights (ZoneGearTiers), or the
// GearTier of its loot group in MonsterStats.cs. The tier decides how many slots (up to 5: the 5th is in
// GearFifthSlot.cs) and abilities a piece has (GearTierShapes) and how likely each ability is (WeaponAbilities,
// ArmorAbilities): the abilities no longer come from the monster's own lists
// (ChrLoot.equipment_loot), and no ability is always there any more.
// The rest stays the game's (FFX.exe 0x398C10): whether gear drops at all (ChrLoot.drop_chance_equipment), who gets
// it (1 chance per party member, 3 more for the one who landed the killing blow), weapon or armor (50/50), its power.
public unsafe partial class MyModule
{
    // Tiers 0..6: 0 the start of the game, 1..4 the zones that follow, 5 and 6 special loot of strong bosses (no zone
    // has them: a monster gets one with GearTier = 5 or 6 in MonsterStats.cs).
    private const int GearTiers = 7;

    // The weights of each tier in each zone: every gear drop draws its tier from its zone's row. In story order.
    // A zone is the first 4 letters of the battle's name (getArea), not of the map's: the Calm Lands plain sets its
    // random battles to tori01..03 (nagi0000.ebp, ATEL 0x20F), so they count as TestToriyama.
    // A zone not listed here: tier 0.
    private static readonly Dictionary<Areas, int[]> ZoneGearTiers = new()
    {
        //                   tier:   0    1    2    3    4    5    6
        [Areas.DreamZanarkand]  = [100,   0,   0,   0,   0,   0,   0],
        [Areas.BaajTemple]      = [100,   0,   0,   0,   0,   0,   0],
        [Areas.CidShip]         = [100,   0,   0,   0,   0,   0,   0],
        [Areas.Besaid]          = [100,   0,   0,   0,   0,   0,   0],
        [Areas.ShipLiki]        = [100,   0,   0,   0,   0,   0,   0],
        [Areas.Kilika]          = [50,   50,   0,   0,   0,   0,   0],
        [Areas.Luca]            = [ 0,  100,   0,   0,   0,   0,   0],
        [Areas.MiihenHighroad]  = [ 0,  100,   0,   0,   0,   0,   0],
        [Areas.MushroomRock]    = [ 0,  75,   25,   0,   0,   0,   0],
        [Areas.Moonflow]        = [  0, 50,   50,   0,   0,   0,   0],
        [Areas.ThunderPlains]   = [  0,  25,  75,   0,   0,   0,   0],
        [Areas.MacalaniaForest] = [  0,  50,  50,   0,   0,   0,   0],
        [Areas.MacalaniaLake]   = [  0,  50,  50,   0,   0,   0,   0],
        [Areas.MacalaniaTemple] = [  0,  50, 50,   0,   0,   0,   0],
        [Areas.Bikanel]         = [  0,   0,  100,  0,   0,   0,   0],
        [Areas.AlBhedHome]      = [  0,   0,  75,  25,   0,   0,   0], // Home, after Bikanel (battles azit03)
        [Areas.Airship]         = [  0,   0,  75,  25,   0,   0,   0],
        [Areas.Bevelle]         = [  0,   0,   50, 50,   0,   0,   0],
        [Areas.BevelleTemple]   = [  0,   0,   50,  50,  25,   0,   0],
        [Areas.TestToriyama]    = [  0,   0,   25, 75,   50,   0,   0], // the Calm Lands plain (see above)
        [Areas.CalmLands]       = [  0,   0,   25,  75,  50,   0,   0], // the Cavern of the Stolen Fayth, the other maps
        [Areas.RemiemTemple]    = [  0,   0,   0,   100, 0,   0,   0], // no gear: only Belgemine and the Magus Sisters
        [Areas.MtGagazet]       = [  0,   0,   0,  100,  0,   0,   0],
        [Areas.ZanarkandRuins]  = [  0,   0,   0,   75, 25,   0,   0],
        [Areas.ZanarkandDome]   = [  0,   0,   0,   75,  25,  25,   0],
        [Areas.SinBattle]       = [  0,   0,   0,   0,   100, 0,   0], // Sin and its fins, from the airship
        [Areas.InsideSin]       = [  0,   0,   0,   50,  50,  0,   0],
        [Areas.OmegaRuins]      = [  0,   0,   0,   0,   100, 0,   0],
        [Areas.BattleSim]       = [  0,   0,   0,   0,   100, 0,   0], // the Monster Arena
    };

    // Per tier: the weights of 1, 2, 3, 4 and 5 slots, then the weights of 0, 1, 2, 3, 4 and 5 abilities. Both numbers
    // come from the same roll: a high roll gives many slots and many abilities, so each weight is the real chance of
    // its number. If a roll would give more abilities than slots, the piece gets one per slot (checkGearTables says so).
    // Tiers 0..4 drafted on 2026-12-03 so that the pieces have as many slots and abilities as the game's drops in the
    // same zones; tier 5 is a draft of its own: 3 or 4 slots, 2 to 4 abilities. Tier 6, drafted on 2026-12-03,
    // is the one with the 5th slot: 4 or 5 slots, 3 to 5 abilities.
    private static readonly (int[] slots, int[] abilities)[] GearTierShapes =
    [
        //   slots: 1   2   3   4   5     abilities: 0   1   2   3   4   5
        (slots: [100, 0,  0,  0,  0], abilities: [ 0, 100, 0,  0,  0,  0]), // tier 0
        (slots: [60, 40,  0,  0,  0], abilities: [ 0, 80, 20,  0,  0,  0]), // tier 1
        (slots: [40, 40, 20,  0,  0], abilities: [ 0, 50, 40,  10,  0,  0]), // tier 2
        (slots: [25, 30, 30,  15,  0], abilities: [ 0, 25, 50,  20,  5,  0]), // tier 3
        (slots: [ 0, 30, 40, 30,  0], abilities: [ 10, 10, 30,  35,  15,  0]), // tier 4
        (slots: [ 0,  0, 20, 70,  10], abilities: [ 0,  0, 0, 50, 50,  5]), // tier 5
        (slots: [ 0,  0, 0,  50, 50], abilities: [ 0,  0, 0, 25, 50, 25]), // tier 6
    ];
    private const int GearMaxSlots = 4;

    // An ability a dropped piece can have: its weight in each tier (0: never in that tier) and, when only some
    // characters can get it, who. An ability not listed is on no dropped piece. A piece never has two abilities of
    // the same group (AutoAbility.group_idx: Fire -40%/-60%/-75%, Sleeptouch/Sleepstrike...), as in the game.
    private sealed record GearAbility(ushort Id, int[] Weights, int[]? Only = null);

    // Tiers 0..4 drafted on 2026-12-03 from the game: in each tier, how often (per thousand abilities dropped) the
    // ability is on the gear the monsters of that tier's zones drop, the Monster Arena left out. Only Magic +3% is in
    // the lists of some characters alone. Break Damage Limit, Break HP Limit and Break MP Limit are left out: everyone
    // has them. Tier 5 is a draft of its own: the strongest abilities of each kind. Tier 6: a copy of tier 5.
    private static readonly GearAbility[] WeaponAbilities =
    [
        //                                    tier: 0    1    2    3    4    5    6
        new(AutoAbilityIds.SENSOR,                 [132,  11,  14,  32,   0,   0,   0]),
        new(AutoAbilityIds.FIRST_STRIKE,           [ 14,   0,   0,   0,   0,  15,  15]),
        new(AutoAbilityIds.INITIATIVE,             [  0,   0,   7,   7,   0,  15,  15]),
        new(AutoAbilityIds.COUNTERATTACK,          [  0,   0,   8,  15,  10,  15,  15]),
        new(AutoAbilityIds.MAGIC_COUNTER,          [  0,   0,   8,   8,  10,  15,  15]),
        new(AutoAbilityIds.MAGIC_BOOSTER,          [  0,   0,   8,   0,   0,  10,  10]),
        new(AutoAbilityIds.ALCHEMY,                [  0,   0,   8,   4,   0,   0,   0]),
        new(AutoAbilityIds.PIERCING,               [221, 258, 215, 215, 241,  15,  15]),
        new(AutoAbilityIds.HALF_MP_COST,           [  0,   0,   0,   0,  16,  10,  10]),
        new(AutoAbilityIds.ONE_MP_COST,            [  0,   0,   8,   0,   6,  15,  15]),
        new(AutoAbilityIds.DOUBLE_OVERDRIVE,       [  0,   0,  13,   0,  28,  25,  25]),
        new(AutoAbilityIds.SOS_OVERDRIVE,          [  0,   0,   2,   2,  12,   0,   0]),
        new(AutoAbilityIds.OVERDRIVE_TO_AP,        [  0,   0,   0,   2,   0,   0,   0]),
        new(AutoAbilityIds.DOUBLE_AP,              [  0,   0,   0,   0,   6,  10,  10]),
        new(AutoAbilityIds.TRIPLE_AP,              [  0,   0,   0,   0,   5,  20,  20]),
        new(AutoAbilityIds.GILLIONAIRE,            [  0,   0,   8,   0,   0,  10,  10]),
        new(AutoAbilityIds.NO_ENCOUNTERS,          [ 57,   0,   0,   0,   0,   0,   0]),
        new(AutoAbilityIds.FIRESTRIKE,             [ 30, 116,  85,  90,  53,  15,  15]),
        new(AutoAbilityIds.ICESTRIKE,              [ 79, 110,  79,  67,  24,  15,  15]),
        new(AutoAbilityIds.LIGHTNINGSTRIKE,        [110, 241, 266, 130,  68,  15,  15]),
        new(AutoAbilityIds.WATERSTRIKE,            [162,  67,  67,  62,  24,  15,  15]),
        new(AutoAbilityIds.DEATHSTRIKE,            [  0,   0,   0,   0,  11,  10,  10]),
        new(AutoAbilityIds.DEATHTOUCH,             [  0,   0,   0,  11,   6,   0,   0]),
        new(AutoAbilityIds.ZOMBIESTRIKE,           [  0,   0,   0,   0,  22,   5,   5]),
        new(AutoAbilityIds.ZOMBIETOUCH,            [  0,   0,   0,   0,  19,   0,   0]),
        new(AutoAbilityIds.STONESTRIKE,            [  0,   0,   0,   0,  14,  10,  10]),
        new(AutoAbilityIds.STONETOUCH,             [  0,   0,  10,  26,  19,   0,   0]),
        new(AutoAbilityIds.POISONSTRIKE,           [  0,   0,   0,   0,  11,   5,   5]),
        new(AutoAbilityIds.POISONTOUCH,            [  0,  52,  18,   9,  35,   0,   0]),
        new(AutoAbilityIds.SLEEPSTRIKE,            [  0,   0,  13,   0,   3,  10,  10]),
        new(AutoAbilityIds.SLEEPTOUCH,             [  0,   0,  14,  22,  27,   0,   0]),
        new(AutoAbilityIds.SILENCESTRIKE,          [  0,   0,   0,   8,   4,  10,  10]),
        new(AutoAbilityIds.SILENCETOUCH,           [  0,  16,   6,  32,  28,   0,   0]),
        new(AutoAbilityIds.DARKSTRIKE,             [  0,   0,   0,   0,  17,  10,  10]),
        new(AutoAbilityIds.DARKTOUCH,              [ 29,  39,   4,  20,  11,   0,   0]),
        new(AutoAbilityIds.SLOWSTRIKE,             [  0,   0,   0,   0,  20,  10,  10]),
        new(AutoAbilityIds.SLOWTOUCH,              [  0,   0,   0,   6,   7,   0,   0]),
        new(AutoAbilityIds.STRENGTH_3,             [ 48,  23,  31,  31,   3,   0,   0]),
        new(AutoAbilityIds.STRENGTH_5,             [ 25,  26,  29,  84,  87,   0,   0]),
        new(AutoAbilityIds.STRENGTH_10,            [  0,  11,   2,   2,  37,  20,  20]),
        new(AutoAbilityIds.STRENGTH_20,            [  0,   0,   0,   0,   0,  40,  40]),
        new(AutoAbilityIds.MAGIC_3,                [ 27,  13,  15,  11,   0,   0,   0], Only: [PlySaveId.PC_YUNA, PlySaveId.PC_LULU]),
        new(AutoAbilityIds.MAGIC_5,                [ 37,  10,  22,  49,  39,   0,   0]),
        new(AutoAbilityIds.MAGIC_10,               [  0,   6,   7,  33,  54,  20,  20]),
        new(AutoAbilityIds.MAGIC_20,               [  0,   0,   0,   0,  11,  40,  40]),
        // The mod's own abilities (NewAbilities.cs), added on 2026-12-03 with no weight yet.
        new(ModAbilityIds.DRAIN,                   [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.MAGIC_DRAIN,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.STRENGTH_25,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.MAGIC_25,                [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.AGILITY_5,               [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.AGILITY_10,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.AGILITY_15,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.AGILITY_20,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.AGILITY_25,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.LUCK_3,                  [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.LUCK_6,                  [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.LUCK_9,                  [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.LUCK_12,                 [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.LUCK_15,                 [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ACCURACY_5,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ACCURACY_10,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ACCURACY_15,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ACCURACY_20,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ACCURACY_25,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_1,       [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_2,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_3,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_4,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_5,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_6,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.BLOOD_MAGIC,             [  0,   0,   0,   0,   0,   0,   0]),
    ];

    private static readonly GearAbility[] ArmorAbilities =
    [
        //                                    tier: 0    1    2    3    4    5    6
        new(AutoAbilityIds.AUTO_POTION,            [  0,   0,   0,   2,   4,   0,   0]),
        new(AutoAbilityIds.HP_STROLL,              [  0,   0,   6,   3,   0,   0,   0]),
        new(AutoAbilityIds.MP_STROLL,              [  0,   0,   5,   3,   0,   0,   0]),
        new(AutoAbilityIds.NO_ENCOUNTERS,          [  0,   0,   0,   9,  25,   0,   0]),
        new(AutoAbilityIds.FIRE_WARD,              [ 10,  58,  41,  49,  14,   0,   0]),
        new(AutoAbilityIds.FIREPROOF,              [  0,   0,   2,   5,  18,   0,   0]),
        new(AutoAbilityIds.FIRE_EATER,             [  0,   0,   0,   7,   4,  10,  10]),
        new(AutoAbilityIds.ICE_WARD,               [ 17,  36,  46,  26,   4,   0,   0]),
        new(AutoAbilityIds.ICEPROOF,               [  0,   3,  10,   5,   7,   0,   0]),
        new(AutoAbilityIds.ICE_EATER,              [  0,   0,   0,   6,   0,  10,  10]),
        new(AutoAbilityIds.LIGHTNING_WARD,         [ 17,  81,  93,  17,  12,   0,   0]),
        new(AutoAbilityIds.LIGHTNINGPROOF,         [  0,   8,   8,   5,  14,   0,   0]),
        new(AutoAbilityIds.LIGHTNING_EATER,        [  0,   0,  12,   0,   0,  10,  10]),
        new(AutoAbilityIds.WATER_WARD,             [192,  17,  32,  33,   4,   0,   0]),
        new(AutoAbilityIds.WATERPROOF,             [ 18,   0,   2,   0,   4,   0,   0]),
        new(AutoAbilityIds.WATER_EATER,            [  0,   0,   0,   0,   0,  10,  10]),
        new(AutoAbilityIds.DEATHPROOF,             [  0,   0,   0,   0,  19,  15,  15]),
        new(AutoAbilityIds.DEATH_WARD,             [  0,   0,   0,  34,   6,   0,   0]),
        new(AutoAbilityIds.ZOMBIEPROOF,            [  0,   0,   0,   0,  27,  10,  10]),
        new(AutoAbilityIds.ZOMBIE_WARD,            [  0,   0,   0,   2,  27,   0,   0]),
        new(AutoAbilityIds.STONEPROOF,             [  0,   0,   0,   0,  17,  15,  15]),
        new(AutoAbilityIds.STONE_WARD,             [  0,   9,  22,  44,  31,   0,   0]),
        new(AutoAbilityIds.POISONPROOF,            [  0,   0,   0,   0,  14,  10,  10]),
        new(AutoAbilityIds.POISON_WARD,            [  0, 114,  57,  31,  21,   0,   0]),
        new(AutoAbilityIds.SLEEPPROOF,             [  0,   0,  19,   0,   6,  10,  10]),
        new(AutoAbilityIds.SLEEP_WARD,             [ 55,  29,  46,  50,  31,   0,   0]),
        new(AutoAbilityIds.SILENCEPROOF,           [  0,   0,   0,  10,  13,  10,  10]),
        new(AutoAbilityIds.SILENCE_WARD,           [ 39,  22,  24,  36,  20,   0,   0]),
        new(AutoAbilityIds.DARKPROOF,              [  0,   0,   0,   0,   0,  10,  10]),
        new(AutoAbilityIds.DARK_WARD,              [221, 103,  42,  36,  13,   0,   0]),
        new(AutoAbilityIds.SLOWPROOF,              [  0,   0,   0,   0,  18,  10,  10]),
        new(AutoAbilityIds.SLOW_WARD,              [  0, 149, 106,  35,  22,   0,   0]),
        new(AutoAbilityIds.CONFUSEPROOF,           [  0,   0,   0,   0,   6,  15,  15]),
        new(AutoAbilityIds.CONFUSE_WARD,           [  0,  41,  37,  56,  58,   0,   0]),
        new(AutoAbilityIds.BERSERKPROOF,           [  0,   0,   0,   0,   8,  10,  10]),
        new(AutoAbilityIds.BERSERK_WARD,           [  0,  79,  61,  51,  19,   0,   0]),
        new(AutoAbilityIds.CURSEPROOF,             [  0,   0,   0,   7,   4,  10,  10]),
        new(AutoAbilityIds.AUTO_SHELL,             [  0,   0,  14,   0,   0,  25,  25]),
        new(AutoAbilityIds.AUTO_PROTECT,           [  0,   0,   0,   0,   9,  25,  25]),
        new(AutoAbilityIds.AUTO_HASTE,             [  0,   0,  13,   0,   0,  20,  20]),
        new(AutoAbilityIds.AUTO_REGEN,             [ 43,   0,   0,   0,   0,  25,  25]),
        new(AutoAbilityIds.AUTO_REFLECT,           [ 65,   0,   0,   0,   0,  10,  10]),
        new(AutoAbilityIds.SOS_SHELL,              [  0,   0,   0,  13,  51,   0,   0]),
        new(AutoAbilityIds.SOS_PROTECT,            [  0,   0,   0,  18,  48,   0,   0]),
        new(AutoAbilityIds.SOS_HASTE,              [  0,   0,   0,   5,  21,   0,   0]),
        new(AutoAbilityIds.SOS_REGEN,              [  0,   0,   9,   0,  35,   0,   0]),
        new(AutoAbilityIds.SOS_REFLECT,            [  0,   0,   0,   3,  16,   0,   0]),
        new(AutoAbilityIds.SOS_NULTIDE,            [  0,  14,   5,  13,   9,   0,   0]),
        new(AutoAbilityIds.SOS_NULFROST,           [  0,  16,   6,  18,   4,   0,   0]),
        new(AutoAbilityIds.SOS_NULSHOCK,           [  0,   7,   2,  16,   6,   0,   0]),
        new(AutoAbilityIds.SOS_NULBLAZE,           [  0,  14,   6,  17,   4,   0,   0]),
        new(AutoAbilityIds.DEFENSE_3,              [ 69,  62,  35,   0,   0,   0,   0]),
        new(AutoAbilityIds.DEFENSE_5,              [ 66,   0,  25,  23,   5,   0,   0]),
        new(AutoAbilityIds.DEFENSE_10,             [  0,   0,   0,  11,  24,  15,  15]),
        new(AutoAbilityIds.DEFENSE_20,             [  0,   0,   0,   0,   2,  40,  40]),
        new(AutoAbilityIds.MAGIC_DEF_3,            [ 73,  14,  31,  26,   0,   0,   0]),
        new(AutoAbilityIds.MAGIC_DEF_5,            [  0,   0,  10,  25,   4,   0,   0]),
        new(AutoAbilityIds.MAGIC_DEF_10,           [  0,   0,  20,  44,   8,  15,  15]),
        new(AutoAbilityIds.MAGIC_DEF_20,           [  0,   0,   0,   0,   8,  40,  40]),
        new(AutoAbilityIds.HP_5,                   [  0,  93,  45,  51,   3,   0,   0]),
        new(AutoAbilityIds.HP_10,                  [  0,   0,   3,  72,  84,   0,   0]),
        new(AutoAbilityIds.HP_20,                  [  0,   0,   0,   0,  16,  25,  25]),
        new(AutoAbilityIds.HP_30,                  [  0,   0,   0,   0,   0,  25,  25]),
        new(AutoAbilityIds.MP_5,                   [  0,  31,  36,  31,   0,   0,   0]),
        new(AutoAbilityIds.MP_10,                  [ 63,   0,   3,  18,  66,   0,   0]),
        new(AutoAbilityIds.MP_20,                  [  0,   0,   0,   0,  35,  15,  15]),
        new(AutoAbilityIds.MP_30,                  [  0,   0,   0,   0,   0,  15,  15]),
        // The mod's own abilities (NewAbilities.cs), added on 2026-12-03 with no weight yet.
        new(ModAbilityIds.HP_40,                   [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.MP_40,                   [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.DEFENSE_25,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.MAGIC_DEF_25,            [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.EVASION_8,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.EVASION_15,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.EVASION_22,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.EVASION_30,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.EVASION_40,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_1,       [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_2,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_3,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_4,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_5,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.ALL_STATS_FLAT_6,        [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.DAMAGE_TAKEN_3,          [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.DAMAGE_TAKEN_6,          [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.DAMAGE_TAKEN_9,          [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.DAMAGE_TAKEN_12,         [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.DAMAGE_TAKEN_15,         [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.SOS_NULALL,              [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.UNSTOPPABLE,             [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.MIND_FORTITUDE,          [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.PURITY,                  [  0,   0,   0,   0,   0,   0,   0]),
        new(ModAbilityIds.MANA_SHIELD,             [  0,   0,   0,   0,   0,   0,   0]),
    ];

    // The tables above are written by hand: a row of the wrong length would only show when a piece drops.
    // Checked once, when the mod starts.
    private static void checkGearTables()
    {
        if (GearTierShapes.Length != GearTiers) logger.Error($"GearDrops: {GearTierShapes.Length} tier shapes for {GearTiers} tiers");
        for (int tier = 0; tier < GearTierShapes.Length; tier++)
        {
            (int[] slots, int[] abilities) = GearTierShapes[tier];
            if (slots.Length != GearSlotsWithFifth || abilities.Length != GearSlotsWithFifth + 1)
            {
                logger.Error($"GearDrops: tier {tier} needs {GearSlotsWithFifth} slot weights and {GearSlotsWithFifth + 1} ability weights");
                continue;
            }

            // With one roll for both, no roll gives more abilities than slots as long as, for each number n, the
            // abilities' share up to n is at least the slots' share up to n.
            long slot_total = 0, ability_total = 0;
            foreach (int w in slots)     slot_total    += Math.Max(w, 0);
            foreach (int w in abilities) ability_total += Math.Max(w, 0);
            if (slot_total == 0 || ability_total == 0)
            {
                logger.Error($"GearDrops: tier {tier} has no slot weight or no ability weight");
                continue;
            }

            long slots_up_to = 0, abilities_up_to = 0;
            for (int n = 0; n <= GearSlotsWithFifth; n++)
            {
                abilities_up_to += Math.Max(abilities[n], 0);
                if (n >= 1) slots_up_to += Math.Max(slots[n - 1], 0);
                if (abilities_up_to * slot_total >= slots_up_to * ability_total) continue;
                logger.Error($"GearDrops: tier {tier}: some rolls give more abilities than slots; those pieces get one ability per slot");
                break;
            }
        }

        foreach ((Areas zone, int[] weights) in ZoneGearTiers)
        {
            if (weights.Length != GearTiers)            logger.Error($"GearDrops: {zone} has {weights.Length} tier weights for {GearTiers} tiers");
            else if (weightedIndex(weights, 0.5) < 0)   logger.Error($"GearDrops: {zone} has no tier weight; it drops tier 0");
        }

        foreach (GearAbility[] pool in new[] { WeaponAbilities, ArmorAbilities })
        {
            var seen = new HashSet<ushort>();
            foreach (GearAbility a in pool)
            {
                if (a.Weights.Length != GearTiers) logger.Error($"GearDrops: ability 0x{a.Id:X4} has {a.Weights.Length} weights for {GearTiers} tiers");
                if (!seen.Add(a.Id))               logger.Error($"GearDrops: ability 0x{a.Id:X4} is listed twice");
            }
        }
    }

    // The game has just made a piece of gear for the spoils: the last one in rewards->gear. Its slots and abilities
    // are drawn again from the monster's tier, then the game names it again from its abilities, as it does at the
    // end of its own function (MsSetWeaponName).
    public int h_BattleRewardsAddGear(int chr_id, ChrLoot* loot, BtlRewardData* rewards)
    {
        int result = FhCall.BattleRewards_AddGear.chain_from(h_BattleRewardsAddGear).fnptr!(chr_id, loot, rewards);
        if (result != 0 || rewards->gear_count == 0) return result;

        ExcelHeader* table = excelHeader(AbilityTable);
        if (table == null || table->element_size != sizeof(AutoAbility)) return result; // groups unknown: the game's piece

        Chr* mon = monsterOfLoot(loot);
        if (mon == null) return result; // the loot of no monster in this battle: the game's piece

        (int tier, string source) = monsterGearTier(mon);
        Equipment* gear = (Equipment*)Unsafe.AsPointer(ref rewards->gear[rewards->gear_count - 1]);
        rollGear(gear, tier);
        FhCall.MsSetWeaponName.fnptr!(gear);

        int slots = gear->slot_count + (hasFifthSlot(gear) ? 1 : 0);
        logger.Info($"Gear drop from m{monsterFile(mon):D3}: tier {tier} ({source}), {(gear->is_armor ? "armor" : "weapon")} " +
                    $"for character {gear->owner}, {slots} slots, abilities " +
                    $"{gear->abilities[0]:X4} {gear->abilities[1]:X4} {gear->abilities[2]:X4} {gear->abilities[3]:X4}" +
                    (hasFifthSlot(gear) ? $" {fifthAbility(gear):X4}" : ""));
        return result;
    }

    // The spoils come from Chr.loot of the monster that died: the game passes that pointer on.
    private static Chr* monsterOfLoot(ChrLoot* loot)
    {
        Chr* monsters = Globals.Battle.monster_characters;
        if (monsters == null || loot == null) return null;
        for (int slot = 0; slot < MonsterSlots; slot++)
            if (monsters[slot].loot == loot) return monsters + slot;
        return null;
    }

    // The monster's tier: GearTier in the loot group of its row in MonsterStats.cs, else drawn from its zone's weights.
    private (int tier, string source) monsterGearTier(Chr* mon)
    {
        Areas       zone = getArea(getFieldName());
        MonsterRow? row  = monsterRow(monsterFile(mon), zone, out MonsterRow? baseRow, out _);
        if ((row?.Loot ?? baseRow?.Loot)?.GearTier is { } own) return (Math.Clamp(own, 0, GearTiers - 1), "MonsterStats.cs");

        int tier = ZoneGearTiers.TryGetValue(zone, out int[]? weights) ? weightedIndex(weights, Random.Shared.NextDouble()) : 0;
        return (Math.Clamp(tier, 0, GearTiers - 1), $"zone {zone}");
    }

    private static void rollGear(Equipment* gear, int tier)
    {
        // One roll for both: see GearTierShapes.
        (int[] slot_weights, int[] ability_weights) = GearTierShapes[tier];
        double roll   = Random.Shared.NextDouble();
        int    slots  = 1 + Math.Max(weightedIndex(slot_weights, roll), 0);
        int    wanted = Math.Min(Math.Max(weightedIndex(ability_weights, roll), 0), slots);

        // The game's 4 slots, then the 5th; all empty until drawn.
        gear->slot_count = (byte)Math.Min(slots, GearMaxSlots);
        gear->__0x7      = slots > GearMaxSlots ? FifthSlotEmpty : FifthSlotNone;
        for (int slot = 0; slot < GearMaxSlots; slot++) gear->abilities[slot] = NoAbility;

        GearAbility[] pool    = gear->is_armor ? ArmorAbilities : WeaponAbilities;
        int[]         weights = new int[pool.Length];
        int           count   = 0;
        while (count < wanted)
        {
            for (int i = 0; i < pool.Length; i++) weights[i] = gearWeight(pool[i], tier, gear, count);
            int pick = weightedIndex(weights, Random.Shared.NextDouble());
            if (pick < 0) break; // nothing left this piece can have
            setGearAbility(gear, count++, pool[pick].Id);
        }
    }

    // An ability's weight for this piece: 0 when the piece's owner can't get it or the piece already has an ability
    // of its group (its first `count` abilities are the ones drawn so far).
    private static int gearWeight(GearAbility ability, int tier, Equipment* gear, int count)
    {
        int weight = tier < ability.Weights.Length ? ability.Weights[tier] : 0;
        if (weight <= 0) return 0;
        if (ability.Only != null && Array.IndexOf(ability.Only, (int)gear->owner) < 0) return 0;
        if (!abilityLoaded(ability.Id)) return 0; // a new ability in a language without its row

        byte group = autoAbility(ability.Id)->group_idx;
        for (int slot = 0; slot < count; slot++)
            if (autoAbility(gearAbility(gear, slot))->group_idx == group) return 0;
        return weight;
    }

    // The index a roll (0 <= roll < 1) lands on when the values of the array, as weights, share the range from 0 to 1
    // in order (negative ones count as 0); -1 when they are all 0. A higher roll never gives a lower index.
    private static int weightedIndex(int[] weights, double roll)
    {
        long total = 0;
        foreach (int w in weights) total += Math.Max(w, 0);
        if (total == 0) return -1;

        double target = roll * total;
        long   upTo   = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            upTo += Math.Max(weights[i], 0);
            if (target < upTo) return i;
        }
        return -1;
    }
}
