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
// GearTier of its loot group in MonsterStats.cs; an elite (elite.cs) drops its zone's highest tier + 1. The tier decides how many slots (up to 5: the 5th is in
// GearFifthSlot.cs) and abilities a piece has (GearTierShapes) and which abilities it can draw (WeaponAbilities,
// ArmorAbilities): the abilities no longer come from the monster's own lists
// (ChrLoot.equipment_loot), and no ability is always there any more, except Piercing on Auron's and Kimahri's weapons
// up to PiercingExtraTopTier.
// The chance that gear drops at all is the game's ChrLoot.drop_chance_equipment, times GearDropChanceMultiplier when
// it is at most GearDropLowChance.
// The rest stays the game's (FFX.exe 0x398C10): who gets it (1 chance per party member, 3 more for the one who
// landed the killing blow), weapon or armor (50/50), its power.
public unsafe partial class MyModule
{
    // Tiers 0..6: 0 the start of the game, the higher ones later in the story (ZoneGearTiers). No zone draws tier 6:
    // only a monster with GearTier = 6 in MonsterStats.cs, or an elite in a zone whose highest tier is 5.
    private const int GearTiers = 7;

    // The weights of each tier in each zone: every gear drop draws its tier from its zone's row. In story order.
    // A zone is the first 4 letters of the battle's name (getArea), not of the map's: the Calm Lands plain sets its
    // random battles to tori01..03 (nagi0000.ebp, ATEL 0x20F), so they count as TestToriyama.
    // A zone not listed here: tier 0.
    private static readonly Dictionary<Areas, int[]> ZoneGearTiers = new()
    {
        //                                   tiers: 0  1  2  3  4  5  6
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
        [Areas.MacalaniaForest] = [  0,  0,  100,   0,   0,   0,   0],
        [Areas.MacalaniaLake]   = [  0,  0,  75,   25,   0,   0,   0],
        [Areas.MacalaniaTemple] = [  0,  0, 75,   25,   0,   0,   0],
        [Areas.Bikanel]         = [  0,   0,  50,  50,   0,   0,   0],
        [Areas.AlBhedHome]      = [  0,   0,  25,  75,   0,   0,   0], // Home, after Bikanel (battles azit03)
        [Areas.Airship]         = [  0,   0,  25,  75,   0,   0,   0],
        [Areas.Bevelle]         = [  0,   0,   0, 100,   0,   0,   0],
        [Areas.BevelleTemple]   = [  0,   0,   0,  100,  0,   0,   0],
        [Areas.TestToriyama]    = [  0,   0,   0, 75,   25,   0,   0], // the Calm Lands plain (see above)
        [Areas.CalmLands]       = [  0,   0,   0,  75,  25,   0,   0], // the Cavern of the Stolen Fayth, the other maps
        [Areas.RemiemTemple]    = [  0,   0,   0,   50, 50,   0,   0], // no gear: only Belgemine and the Magus Sisters
        [Areas.MtGagazet]       = [  0,   0,   0,  50,  50,   0,   0],
        [Areas.ZanarkandRuins]  = [  0,   0,   0,   25, 75,   0,   0],
        [Areas.ZanarkandDome]   = [  0,   0,   0,   25,  75,  0,   0],
        [Areas.SinBattle]       = [  0,   0,   0,   0,   0, 100,   0], // Sin and its fins, from the airship
        [Areas.InsideSin]       = [  0,   0,   0,   0,  90,  10,   0],
        [Areas.OmegaRuins]      = [  0,   0,   0,   0,   75, 25,   0],
        [Areas.BattleSim]       = [  0,   0,   0,   0,   100, 0,   0], // the Monster Arena
    };

    // Per tier: the weights of 1, 2, 3, 4 and 5 slots, then the weights of 0, 1, 2, 3, 4 and 5 abilities. Both numbers
    // come from the same roll: a high roll gives many slots and many abilities, so each weight is the real chance of
    // its number. If a roll would give more abilities than slots, the piece gets one per slot (checkGearTables says so).
    // Tiers 0..4 drafted on 2026-12-03 so that the pieces have as many slots and abilities as the game's drops in the
    // same zones; tiers 5 and 6 are drafts of their own, the only ones with a 5th slot.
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

    // An ability a dropped piece can have: the tiers it drops in and, when only some characters can get it, who.
    // Each ability of a piece is drawn among the ones its tier lists, all equally likely. An ability not listed is on
    // no dropped piece. A piece never has two abilities of the same group (AutoAbility.group_idx: Fire -40%/-60%/-75%,
    // Sleeptouch/Sleepstrike...), as in the game.
    private sealed record GearAbility(ushort Id, int[] Tiers, int[]? Only = null);

    // Drafted on 2026-12-04 by design, not from the game: the weak abilities drop early, the strong ones late.
    // An ability with stronger versions (Strength +1..+5, Ward/Proof/Eater, Touch/Strike, SOS/Auto, Half/One MP
    // Cost...) climbs the tiers level by level, and in tiers 5 and 6 only the strongest version is
    // left; a Proof that Unstoppable, Mind Fortitude or Purity covers counts as a weaker version. Tier 6 = tier 5 plus
    // Auto-Haste; tier 6 gives more slots and abilities instead. Each tier is in its own column.
    // Break Damage Limit, Break HP Limit and Break MP Limit are left out: everyone has them.
    // Some weapon abilities are for some characters alone (the user's lists, 2026-12-04). Declared before the tables:
    // static fields are set in the order they are written, and a table would otherwise find these still null.
    private static readonly int[] StrengthWielders = [PlySaveId.PC_TIDUS, PlySaveId.PC_AURON, PlySaveId.PC_KIMAHRI, PlySaveId.PC_WAKKA, PlySaveId.PC_RIKKU]; // not Yuna, Lulu
    private static readonly int[] MagicWielders    = [PlySaveId.PC_YUNA, PlySaveId.PC_KIMAHRI, PlySaveId.PC_LULU, PlySaveId.PC_RIKKU];                   // not Tidus, Auron, Wakka
    private static readonly int[] PiercingWielders = [PlySaveId.PC_AURON, PlySaveId.PC_KIMAHRI];

    // A weapon for Auron or Kimahri up to this tier always has Piercing, on top of what its tier gives: one more slot
    // and Piercing in it (the user, 2026-12-07). Above this tier Piercing is one of the abilities drawn.
    private const int PiercingExtraTopTier = 4;

    private static readonly GearAbility[] WeaponAbilities =
    [
        //                                   tiers: 0  1  2  3  4  5  6
        new(AutoAbilityIds.SENSOR,                 [0, 1, 2               ]),
        new(AutoAbilityIds.FIRST_STRIKE,           [   1, 2, 3, 4, 5, 6]),
        new(AutoAbilityIds.INITIATIVE,             [   1, 2, 3, 4, 5, 6]),
        new(AutoAbilityIds.COUNTERATTACK,          [      2, 3, 4, 5, 6]),
        new(AutoAbilityIds.MAGIC_COUNTER,          [         3, 4, 5, 6]),
        new(AutoAbilityIds.MAGIC_BOOSTER,          [         3, 4, 5, 6]),
        new(AutoAbilityIds.ALCHEMY,                [      2, 3, 4, 5, 6]),
        new(AutoAbilityIds.PIERCING,               [               5, 6], Only: PiercingWielders), // below: always there, see PiercingExtraTopTier
        new(AutoAbilityIds.HALF_MP_COST,           [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.ONE_MP_COST,            [         3, 4, 5, 6]),
        new(AutoAbilityIds.DOUBLE_OVERDRIVE,       [         3, 4, 5, 6]),
        new(AutoAbilityIds.SOS_OVERDRIVE,          [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.GILLIONAIRE,            [            4, 5, 6]),
        new(AutoAbilityIds.NO_ENCOUNTERS,          [      2, 3, 4      ]),
        new(AutoAbilityIds.FIRESTRIKE,             [0, 1, 2, 3, 4      ]),
        new(AutoAbilityIds.ICESTRIKE,              [0, 1, 2, 3, 4      ]),
        new(AutoAbilityIds.LIGHTNINGSTRIKE,        [0, 1, 2, 3, 4      ]),
        new(AutoAbilityIds.WATERSTRIKE,            [0, 1, 2, 3, 4      ]),
        new(AutoAbilityIds.DEATHSTRIKE,            [               5, 6]),
        new(AutoAbilityIds.DEATHTOUCH,             [         3, 4      ]),
        new(AutoAbilityIds.ZOMBIESTRIKE,           [         3, 4      ]),
        new(AutoAbilityIds.ZOMBIETOUCH,            [      2, 3         ]),
        new(AutoAbilityIds.STONESTRIKE,            [         3, 4, 5, 6]),
        new(AutoAbilityIds.STONETOUCH,             [      2, 3         ]),
        new(AutoAbilityIds.POISONSTRIKE,           [      2, 3, 4      ]),
        new(AutoAbilityIds.POISONTOUCH,            [0, 1, 2, 3         ]),
        new(AutoAbilityIds.SLEEPSTRIKE,            [      2, 3, 4, 5, 6]),
        new(AutoAbilityIds.SLEEPTOUCH,             [0, 1, 2, 3         ]),
        new(AutoAbilityIds.SILENCESTRIKE,          [      2, 3, 4, 5, 6]),
        new(AutoAbilityIds.SILENCETOUCH,           [0, 1, 2, 3         ]),
        new(AutoAbilityIds.DARKSTRIKE,             [      2, 3, 4, 5, 6]),
        new(AutoAbilityIds.DARKTOUCH,              [0, 1, 2, 3         ]),
        new(AutoAbilityIds.SLOWSTRIKE,             [      2, 3, 4, 5, 6]),
        new(AutoAbilityIds.SLOWTOUCH,              [0, 1, 2, 3         ]),
        new(AutoAbilityIds.STRENGTH_3,             [0, 1, 2               ], Only: StrengthWielders),
        new(AutoAbilityIds.STRENGTH_5,             [   1, 2, 3            ], Only: StrengthWielders),
        new(AutoAbilityIds.STRENGTH_10,            [      2, 3, 4         ], Only: StrengthWielders),
        new(AutoAbilityIds.STRENGTH_20,            [         3, 4, 5      ], Only: StrengthWielders),
        new(AutoAbilityIds.MAGIC_3,                [0, 1, 2               ], Only: MagicWielders),
        new(AutoAbilityIds.MAGIC_5,                [   1, 2, 3            ], Only: MagicWielders),
        new(AutoAbilityIds.MAGIC_10,               [      2, 3, 4         ], Only: MagicWielders),
        new(AutoAbilityIds.MAGIC_20,               [         3, 4, 5      ], Only: MagicWielders),
        // The mod's own abilities (NewAbilities.cs).
        new(ModAbilityIds.DRAIN,                   [         3, 4, 5, 6]),
        new(ModAbilityIds.MAGIC_DRAIN,             [         3, 4, 5, 6]),
        new(ModAbilityIds.STRENGTH_FLAT_5,         [            4, 5, 6], Only: StrengthWielders),
        new(ModAbilityIds.MAGIC_FLAT_10,           [            4, 5, 6], Only: MagicWielders),
        new(ModAbilityIds.AGILITY_5,               [0, 1, 2           ]),
        new(ModAbilityIds.AGILITY_10,              [   1, 2, 3         ]),
        new(ModAbilityIds.AGILITY_15,              [      2, 3, 4      ]),
        new(ModAbilityIds.AGILITY_20,              [         3, 4, 5   ]),
        new(ModAbilityIds.AGILITY_25,              [            4, 5, 6]),
        new(ModAbilityIds.LUCK_3,                  [0, 1, 2               ]),
        new(ModAbilityIds.LUCK_6,                  [   1, 2, 3            ]),
        new(ModAbilityIds.LUCK_9,                  [      2, 3, 4         ]),
        new(ModAbilityIds.LUCK_12,                 [         3, 4, 5      ]),
        new(ModAbilityIds.LUCK_15,                 [            4, 5, 6]),
        new(ModAbilityIds.ACCURACY_5,              [0, 1, 2               ]),
        new(ModAbilityIds.ACCURACY_10,             [   1, 2, 3            ]),
        new(ModAbilityIds.ACCURACY_15,             [      2, 3, 4         ]),
        new(ModAbilityIds.ACCURACY_20,             [         3, 4, 5      ]),
        new(ModAbilityIds.ACCURACY_25,             [            4, 5, 6]),
        new(ModAbilityIds.ALL_STATS_FLAT_1,        [   1, 2, 3         ]),
        new(ModAbilityIds.ALL_STATS_FLAT_2,        [      2, 3, 4      ]),
        new(ModAbilityIds.ALL_STATS_FLAT_3,        [         3, 4, 5   ]),
        new(ModAbilityIds.ALL_STATS_FLAT_4,        [            4, 5, 6]),
        new(ModAbilityIds.BLOOD_MAGIC,             [         3, 4, 5, 6]),
        new(ModAbilityIds.TETRASTRIKE,             [            4, 5, 6]),
    ];

    private static readonly GearAbility[] ArmorAbilities =
    [
        //                                   tiers: 0  1  2  3  4  5  6
        new(AutoAbilityIds.AUTO_POTION,            [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.HP_STROLL,              [0, 1, 2, 3         ]),
        new(AutoAbilityIds.MP_STROLL,              [0, 1, 2, 3         ]),
        new(AutoAbilityIds.NO_ENCOUNTERS,          [      2, 3, 4      ]),
        new(AutoAbilityIds.FIRE_WARD,              [0, 1, 2            ]),
        new(AutoAbilityIds.FIREPROOF,              [      2, 3, 4      ]),
        new(AutoAbilityIds.FIRE_EATER,             [            4, 5, 6]),
        new(AutoAbilityIds.ICE_WARD,               [0, 1, 2            ]),
        new(AutoAbilityIds.ICEPROOF,               [      2, 3, 4      ]),
        new(AutoAbilityIds.ICE_EATER,              [            4, 5, 6]),
        new(AutoAbilityIds.LIGHTNING_WARD,         [0, 1, 2            ]),
        new(AutoAbilityIds.LIGHTNINGPROOF,         [      2, 3, 4      ]),
        new(AutoAbilityIds.LIGHTNING_EATER,        [            4, 5, 6]),
        new(AutoAbilityIds.WATER_WARD,             [0, 1, 2            ]),
        new(AutoAbilityIds.WATERPROOF,             [      2, 3, 4      ]),
        new(AutoAbilityIds.WATER_EATER,            [            4, 5, 6]),
        new(AutoAbilityIds.DEATHPROOF,             [         3, 4, 5, 6]),
        new(AutoAbilityIds.DEATH_WARD,             [   1, 2, 3         ]),
        new(AutoAbilityIds.ZOMBIEPROOF,            [         3, 4      ]),
        new(AutoAbilityIds.ZOMBIE_WARD,            [      2, 3         ]),
        new(AutoAbilityIds.STONEPROOF,             [      2, 3, 4      ]),
        new(AutoAbilityIds.STONE_WARD,             [0, 1, 2, 3         ]),
        new(AutoAbilityIds.POISONPROOF,            [      2, 3, 4      ]),
        new(AutoAbilityIds.POISON_WARD,            [0, 1, 2, 3         ]),
        new(AutoAbilityIds.SLEEPPROOF,             [      2, 3, 4      ]),
        new(AutoAbilityIds.SLEEP_WARD,             [0, 1, 2, 3         ]),
        new(AutoAbilityIds.SILENCEPROOF,           [      2, 3, 4      ]),
        new(AutoAbilityIds.SILENCE_WARD,           [0, 1, 2, 3         ]),
        new(AutoAbilityIds.DARKPROOF,              [      2, 3, 4      ]),
        new(AutoAbilityIds.DARK_WARD,              [0, 1, 2, 3         ]),
        new(AutoAbilityIds.SLOWPROOF,              [      2, 3, 4      ]),
        new(AutoAbilityIds.SLOW_WARD,              [0, 1, 2, 3         ]),
        new(AutoAbilityIds.CONFUSEPROOF,           [      2, 3, 4      ]),
        new(AutoAbilityIds.CONFUSE_WARD,           [0, 1, 2, 3         ]),
        new(AutoAbilityIds.BERSERKPROOF,           [      2, 3, 4      ]),
        new(AutoAbilityIds.BERSERK_WARD,           [0, 1, 2, 3         ]),
        new(AutoAbilityIds.CURSEPROOF,             [         3, 4, 5, 6]),
        new(AutoAbilityIds.AUTO_SHELL,             [            4, 5, 6]),
        new(AutoAbilityIds.AUTO_PROTECT,           [            4, 5, 6]),
        new(AutoAbilityIds.AUTO_HASTE,             [                  6]),
        new(AutoAbilityIds.AUTO_REGEN,             [            4, 5, 6]),
        new(AutoAbilityIds.AUTO_REFLECT,           [            4, 5, 6]),
        new(AutoAbilityIds.SOS_SHELL,              [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.SOS_PROTECT,            [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.SOS_HASTE,              [      2, 3, 4      ]),
        new(AutoAbilityIds.SOS_REGEN,              [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.SOS_REFLECT,            [   1, 2, 3, 4      ]),
        new(AutoAbilityIds.SOS_NULTIDE,            [      2, 3, 4      ]), // Nul at the start of a battle (abilities.cs)
        new(AutoAbilityIds.SOS_NULFROST,           [      2, 3, 4      ]),
        new(AutoAbilityIds.SOS_NULSHOCK,           [      2, 3, 4      ]),
        new(AutoAbilityIds.SOS_NULBLAZE,           [      2, 3, 4      ]),
        new(AutoAbilityIds.DEFENSE_3,              [0, 1               ]),
        new(AutoAbilityIds.DEFENSE_5,              [   1, 2            ]),
        new(AutoAbilityIds.DEFENSE_10,             [      2, 3         ]),
        new(AutoAbilityIds.DEFENSE_20,             [         3, 4      ]),
        new(AutoAbilityIds.MAGIC_DEF_3,            [0, 1               ]),
        new(AutoAbilityIds.MAGIC_DEF_5,            [   1, 2            ]),
        new(AutoAbilityIds.MAGIC_DEF_10,           [      2, 3         ]),
        new(AutoAbilityIds.MAGIC_DEF_20,           [         3, 4      ]),
        new(AutoAbilityIds.HP_5,                   [0, 1               ]),
        new(AutoAbilityIds.HP_10,                  [   1, 2            ]),
        new(AutoAbilityIds.HP_20,                  [      2, 3         ]),
        new(AutoAbilityIds.HP_30,                  [         3, 4      ]),
        new(AutoAbilityIds.MP_5,                   [0, 1               ]),
        new(AutoAbilityIds.MP_10,                  [   1, 2            ]),
        new(AutoAbilityIds.MP_20,                  [      2, 3         ]),
        new(AutoAbilityIds.MP_30,                  [         3, 4      ]),
        // The mod's own abilities (NewAbilities.cs).
        new(ModAbilityIds.HP_40,                   [            4, 5, 6]),
        new(ModAbilityIds.MP_40,                   [            4, 5, 6]),
        new(ModAbilityIds.DEFENSE_FLAT_20,         [            4, 5, 6]),
        new(ModAbilityIds.MAGIC_DEF_FLAT_20,       [            4, 5, 6]),
        new(ModAbilityIds.EVASION_8,               [0, 1               ]),
        new(ModAbilityIds.EVASION_15,              [   1, 2            ]),
        new(ModAbilityIds.EVASION_22,              [      2, 3         ]),
        new(ModAbilityIds.EVASION_30,              [         3, 4      ]),
        new(ModAbilityIds.EVASION_40,              [            4, 5, 6]),
        new(ModAbilityIds.ALL_STATS_FLAT_1,        [0, 1, 2            ]),
        new(ModAbilityIds.ALL_STATS_FLAT_2,        [   1, 2, 3         ]),
        new(ModAbilityIds.ALL_STATS_FLAT_3,        [      2, 3, 4      ]),
        new(ModAbilityIds.ALL_STATS_FLAT_4,        [         3, 4, 5, 6]),
        new(ModAbilityIds.DAMAGE_TAKEN_3,          [0, 1               ]),
        new(ModAbilityIds.DAMAGE_TAKEN_6,          [   1, 2            ]),
        new(ModAbilityIds.DAMAGE_TAKEN_9,          [      2, 3         ]),
        new(ModAbilityIds.DAMAGE_TAKEN_12,         [         3, 4      ]),
        new(ModAbilityIds.DAMAGE_TAKEN_15,         [            4, 5, 6]),
        new(ModAbilityIds.SOS_NULALL,              [         3, 4, 5, 6]),
        new(ModAbilityIds.UNSTOPPABLE,             [            4, 5, 6]),
        new(ModAbilityIds.MIND_FORTITUDE,          [            4, 5, 6]),
        new(ModAbilityIds.PURITY,                  [            4, 5, 6]),
        new(ModAbilityIds.MANA_SHIELD,             [      2, 3, 4, 5, 6]),
        new(ModAbilityIds.TETRA_EATER,             [            4, 5, 6]),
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
                foreach (int tier in a.Tiers)
                    if (tier < 0 || tier >= GearTiers) logger.Error($"GearDrops: ability 0x{a.Id:X4} lists tier {tier}; tiers are 0..{GearTiers - 1}");
                if (!seen.Add(a.Id)) logger.Error($"GearDrops: ability 0x{a.Id:X4} is listed twice");
            }
        }
    }

    // Low gear drop chances x2 (2026-12-04): only a game chance up to GearDropLowChance; the others stay the game's.
    // The game's chance is 0..255 (rand % 255 < chance, so 255 = always). Still at most one piece per monster: the
    // game rolls once.
    private const int GearDropChanceMultiplier = 2;
    private const int GearDropLowChance        = 16;

    // The game rolls the spoils of one dead monster. The gear chance is raised for this roll only and put back after:
    // the loot data stays the game's, so a chance is never doubled twice (a ChrLoot read again, by the next monster
    // of the same kind or the next battle, finds the game's value). An elite's spoils have their own roll (elite.cs).
    public void h_SpoilsRoll(int killer_id, Chr* mon, ChrLoot* loot, int overkill, int flags)
    {
        brotherhoodBossDefeated(mon); // Brotherhood.cs: the death of a main boss upgrades it

        if (loot != null && isElite(mon))
        {
            eliteSpoilsRoll(killer_id, mon, loot, overkill, flags);
            return;
        }
        if (loot == null || loot->drop_chance_equipment > GearDropLowChance)
        {
            SpoilsRoll.chain_from(h_SpoilsRoll).fnptr!(killer_id, mon, loot, overkill, flags);
            return;
        }

        byte chance = loot->drop_chance_equipment;
        loot->drop_chance_equipment = (byte)Math.Min(chance * GearDropChanceMultiplier, byte.MaxValue);
        try     { SpoilsRoll.chain_from(h_SpoilsRoll).fnptr!(killer_id, mon, loot, overkill, flags); }
        finally { loot->drop_chance_equipment = chance; }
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

    // The monster's tier: GearTier in the loot group of its row in MonsterStats.cs; else, for an elite (elite.cs), the
    // highest tier its zone drops + 1 (2026-12-04); else drawn from its zone's weights.
    private (int tier, string source) monsterGearTier(Chr* mon)
    {
        Areas       zone = getArea(getFieldName());
        MonsterRow? row  = monsterRow(monsterFile(mon), zone, out MonsterRow? baseRow, out _);
        if ((row?.Loot ?? baseRow?.Loot)?.GearTier is { } own) return (Math.Clamp(own, 0, GearTiers - 1), "MonsterStats.cs");

        ZoneGearTiers.TryGetValue(zone, out int[]? weights);
        if (isElite(mon))
        {
            int top = 0; // a zone not listed drops tier 0
            for (int t = 0; weights != null && t < weights.Length; t++) if (weights[t] > 0) top = t;
            return (Math.Min(top + 1, GearTiers - 1), $"elite, zone {zone}");
        }

        int tier = weights != null ? weightedIndex(weights, Random.Shared.NextDouble()) : 0;
        return (Math.Clamp(tier, 0, GearTiers - 1), $"zone {zone}");
    }

    private static void rollGear(Equipment* gear, int tier)
    {
        // One roll for both: see GearTierShapes.
        (int[] slot_weights, int[] ability_weights) = GearTierShapes[tier];
        double roll   = Random.Shared.NextDouble();
        int    slots  = 1 + Math.Max(weightedIndex(slot_weights, roll), 0);
        int    wanted = Math.Min(Math.Max(weightedIndex(ability_weights, roll), 0), slots);

        // Piercing on top of the roll, with a slot of its own: see PiercingExtraTopTier.
        bool piercing = gear->is_weapon && tier <= PiercingExtraTopTier && Array.IndexOf(PiercingWielders, (int)gear->owner) >= 0;
        if (piercing)
        {
            slots  = Math.Min(slots + 1, GearSlotsWithFifth);
            wanted = Math.Min(wanted + 1, slots);
        }

        // The game's 4 slots, then the 5th; all empty until drawn.
        gear->slot_count = (byte)Math.Min(slots, GearMaxSlots);
        gear->__0x7      = slots > GearMaxSlots ? FifthSlotEmpty : FifthSlotNone;
        for (int slot = 0; slot < GearMaxSlots; slot++) gear->abilities[slot] = NoAbility;

        // Every ability this piece can still get counts 1: the draw is even among them.
        GearAbility[] pool    = gear->is_armor ? ArmorAbilities : WeaponAbilities;
        int[]         weights = new int[pool.Length];
        int           count   = 0;
        if (piercing) setGearAbility(gear, count++, AutoAbilityIds.PIERCING);
        while (count < wanted)
        {
            for (int i = 0; i < pool.Length; i++) weights[i] = gearCanHave(pool[i], tier, gear, count) ? 1 : 0;
            int pick = weightedIndex(weights, Random.Shared.NextDouble());
            if (pick < 0) break; // nothing left this piece can have
            setGearAbility(gear, count++, pool[pick].Id);
        }
    }

    // Whether this piece can get the ability: its tier is listed, its owner may have it and the piece has no ability
    // of its group yet (its first `count` abilities are the ones drawn so far).
    private static bool gearCanHave(GearAbility ability, int tier, Equipment* gear, int count)
    {
        if (Array.IndexOf(ability.Tiers, tier) < 0) return false;
        if (ability.Only != null && Array.IndexOf(ability.Only, (int)gear->owner) < 0) return false;
        if (!abilityLoaded(ability.Id)) return false; // a new ability in a language without its row

        byte group = autoAbility(ability.Id)->group_idx;
        for (int slot = 0; slot < count; slot++)
            if (autoAbility(gearAbility(gear, slot))->group_idx == group) return false;
        return true;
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
