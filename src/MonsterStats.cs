using System.Collections.Generic;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;

namespace ffx_doom;

// One monster in one zone, as the player meets it with the mod.
// Stats: always complete. Elements, statuses and loot: optional; a group that is not written keeps the game's values,
// and inside a group only the fields that are written change.
public sealed class MonsterRow(int file, string name, MonsterRow.StatGroup stats,
                               MonsterRow.ElementGroup? elements = null, MonsterRow.StatusGroup? statuses = null,
                               MonsterRow.LootGroup? loot = null)
{
    public int           File     { get; } = file; // battle/mon/_mXXX: the number the game loads the monster by
    public string        Name     { get; } = name;
    public StatGroup     Stats    { get; } = stats;
    public ElementGroup? Elements { get; } = elements;
    public StatusGroup?  Statuses { get; } = statuses;
    public LootGroup?    Loot     { get; } = loot;

    public sealed class StatGroup
    {
        public required int  HP       { get; init; }
        public required int  MP       { get; init; }
        public required int  Overkill { get; init; }
        public required byte Str      { get; init; }
        public required byte Def      { get; init; }
        public required byte Mag      { get; init; }
        public required byte MDef     { get; init; }
        public required byte Agi      { get; init; }
        public required byte Luck     { get; init; }
        public required byte Eva      { get; init; }
        public required byte Acc      { get; init; }
    }

    // What an element does to the monster. Each field is the whole set of elements, as the game keeps it.
    public sealed class ElementGroup
    {
        public ElementFlags? Absorb { get; init; }
        public ElementFlags? Immune { get; init; }
        public ElementFlags? Half   { get; init; }
        public ElementFlags? Weak   { get; init; }
    }

    // Resistance to each status, 0..255 (255: immune), and the game's special immunities (Armored, Zanmato...).
    public sealed class StatusGroup
    {
        public byte? Death       { get; init; }
        public byte? Zombie      { get; init; }
        public byte? Petrify     { get; init; }
        public byte? Poison      { get; init; }
        public byte? PowerBreak  { get; init; }
        public byte? MagicBreak  { get; init; }
        public byte? ArmorBreak  { get; init; }
        public byte? MentalBreak { get; init; }
        public byte? Confusion   { get; init; }
        public byte? Berserk     { get; init; }
        public byte? Provoke     { get; init; }
        public byte? Threaten    { get; init; }
        public byte? Sleep       { get; init; }
        public byte? Silence     { get; init; }
        public byte? Darkness    { get; init; }
        public byte? Shell       { get; init; }
        public byte? Protect     { get; init; }
        public byte? Reflect     { get; init; }
        public byte? NulTide     { get; init; }
        public byte? NulBlaze    { get; init; }
        public byte? NulShock    { get; init; }
        public byte? NulFrost    { get; init; }
        public byte? Regen       { get; init; }
        public byte? Haste       { get; init; }
        public byte? Slow        { get; init; }
        public StatusExtraFlags? ExtraResist { get; init; } // Curse, Doom...: the statuses the map above does not hold
        public ChrResistFlags?   Special     { get; init; } // Armored, immune to Life, to Zanmato, to Sensor...
    }

    public sealed class LootGroup
    {
        public ushort? Gil        { get; init; }
        public ushort? AP         { get; init; }
        public ushort? APOverkill { get; init; }
        public Drop?   Drop1      { get; init; }
        public Drop?   Drop1Rare  { get; init; }
        public Drop?   Drop2      { get; init; }
        public Drop?   Drop2Rare  { get; init; }
        public Drop?   Overkill1      { get; init; }
        public Drop?   Overkill1Rare  { get; init; }
        public Drop?   Overkill2      { get; init; }
        public Drop?   Overkill2Rare  { get; init; }
        public Drop?   Steal      { get; init; }
        public Drop?   StealRare  { get; init; }
        public Drop?   Bribe      { get; init; }
        public int?    GearTier   { get; init; } // the tier of the gear it drops (GearDrops.cs); not written: drawn from its zone's weights
    }

    public readonly record struct Drop(ushort Item, byte Amount);
}

// The stats of every monster, zone by zone (zones in story order).
// A monster in more than one zone has a row in each: its first row in this table is its base row, the others are
// its variants. monsterRow() gives the row of the battle's zone, or the base row when that zone has none; in a
// variant, a group that is not written comes from the base row.
// Generated on 2026-12-03 from the formulas doomMonsters used until then (with the game's own rule that Str, Def,
// Mag, MDef, Agi, Luck and Acc are at least 1), for every monster of every battle formation in the game except the
// test battles: nothing changed in game when the table replaced the formulas.
public unsafe partial class MyModule
{
    private static Dictionary<int, MonsterRow>?          monsterBase;   // file -> its base row
    private static Dictionary<(int, Areas), MonsterRow>? monsterInZone; // (file, zone) -> the zone's row

    private static void indexMonsters()
    {
        monsterBase   = new();
        monsterInZone = new();
        foreach ((Areas zone, MonsterRow[] monsters) in MonsterZones)
            foreach (MonsterRow row in monsters)
            {
                if (!monsterInZone.TryAdd((row.File, zone), row))
                    logger.Error($"MonsterStats: m{row.File:D3} has two rows in {zone}; the first one is used");
                monsterBase.TryAdd(row.File, row);
            }
    }

    // The monster's file number, the key of the table: the game loads battle/mon/_mXXX by it
    // (FFX.exe 0x384070: "m%03d" of chr_id & 0x3FF).
    private static int monsterFile(Chr* mon) => mon->chr_id & 0x3FF;

    // The row of a monster in a zone: the zone's own row (zoneRow true), else the monster's base row, else null
    // (not in the table). baseRow is the row the missing optional groups come from.
    private static MonsterRow? monsterRow(int file, Areas zone, out MonsterRow? baseRow, out bool zoneRow)
    {
        if (monsterBase == null) indexMonsters();
        monsterBase!.TryGetValue(file, out baseRow);
        zoneRow = monsterInZone!.TryGetValue((file, zone), out MonsterRow? row);
        return zoneRow ? row : baseRow;
    }

    // Chr+0xF60: what is left of the overkill threshold. The game sets it with ram.overkill_threshold when the
    // monster enters the battle and lowers it with the damage taken; Fahrenheit does not name it.
    private const int ChrOverkillLeft = 0xF60;

    private static void applyMonsterRow(Chr* mon, MonsterRow row, MonsterRow? baseRow)
    {
        MonsterRow.StatGroup s = row.Stats;
        mon->ram.max_hp = s.HP;       mon->ram.hp = s.HP;
        mon->ram.max_mp = s.MP;       mon->ram.mp = s.MP;
        mon->ram.overkill_threshold = s.Overkill;
        *(int*)((byte*)mon + ChrOverkillLeft) = s.Overkill;
        mon->ram.strength      = s.Str;
        mon->ram.defense       = s.Def;
        mon->ram.magic         = s.Mag;
        mon->ram.magic_defense = s.MDef;
        mon->ram.agility       = s.Agi;
        mon->ram.luck          = s.Luck;
        mon->ram.evasion       = s.Eva;
        mon->ram.accuracy      = s.Acc;

        if ((row.Elements ?? baseRow?.Elements) is { } e)
        {
            if (e.Absorb is { } absorb) mon->ram.elem_absorb = absorb;
            if (e.Immune is { } immune) mon->ram.elem_ignore = immune;
            if (e.Half   is { } half)   mon->ram.elem_resist = half;
            if (e.Weak   is { } weak)   mon->ram.elem_weak   = weak;
        }

        if ((row.Statuses ?? baseRow?.Statuses) is { } st)
        {
            ref StatusMap r = ref mon->ram.status_resist;
            if (st.Death       is { } a) r.death         = a;
            if (st.Zombie      is { } b) r.zombie        = b;
            if (st.Petrify     is { } c) r.petrification = c;
            if (st.Poison      is { } d) r.poison        = d;
            if (st.PowerBreak  is { } f) r.power_break   = f;
            if (st.MagicBreak  is { } g) r.magic_break   = g;
            if (st.ArmorBreak  is { } h) r.armor_break   = h;
            if (st.MentalBreak is { } i) r.mental_break  = i;
            if (st.Confusion   is { } j) r.confusion     = j;
            if (st.Berserk     is { } k) r.berserk       = k;
            if (st.Provoke     is { } l) r.provoke       = l;
            if (st.Threaten    is { } m) r.threaten      = m;
            if (st.Sleep       is { } n) r.sleep         = n;
            if (st.Silence     is { } o) r.silence       = o;
            if (st.Darkness    is { } p) r.darkness      = p;
            if (st.Shell       is { } q) r.shell         = q;
            if (st.Protect     is { } t) r.protect       = t;
            if (st.Reflect     is { } u) r.reflect       = u;
            if (st.NulTide     is { } v) r.nul_tide      = v;
            if (st.NulBlaze    is { } w) r.nul_blaze     = w;
            if (st.NulShock    is { } x) r.nul_shock     = x;
            if (st.NulFrost    is { } y) r.nul_frost     = y;
            if (st.Regen       is { } z) r.regen         = z;
            if (st.Haste       is { } aa) r.haste        = aa;
            if (st.Slow        is { } ab) r.slow         = ab;
            if (st.ExtraResist is { } extra)   mon->ram.status_resist_extra = extra;
            if (st.Special     is { } special) mon->ram.special_resistances = special;
        }

        if ((row.Loot ?? baseRow?.Loot) is { } lt && mon->loot != null)
        {
            ChrLoot* loot = mon->loot;
            if (lt.Gil        is { } gil) loot->gil         = gil;
            if (lt.AP         is { } ap)  loot->ap          = ap;
            if (lt.APOverkill is { } apo) loot->ap_overkill = apo;
            setDrop(ref loot->item_loot.item_primary_common,            ref loot->item_loot.amount_primary_common,            lt.Drop1);
            setDrop(ref loot->item_loot.item_primary_rare,              ref loot->item_loot.amount_primary_rare,              lt.Drop1Rare);
            setDrop(ref loot->item_loot.item_secondary_common,          ref loot->item_loot.amount_secondary_common,          lt.Drop2);
            setDrop(ref loot->item_loot.item_secondary_rare,            ref loot->item_loot.amount_secondary_rare,            lt.Drop2Rare);
            setDrop(ref loot->item_loot_overkill.item_primary_common,   ref loot->item_loot_overkill.amount_primary_common,   lt.Overkill1);
            setDrop(ref loot->item_loot_overkill.item_primary_rare,     ref loot->item_loot_overkill.amount_primary_rare,     lt.Overkill1Rare);
            setDrop(ref loot->item_loot_overkill.item_secondary_common, ref loot->item_loot_overkill.amount_secondary_common, lt.Overkill2);
            setDrop(ref loot->item_loot_overkill.item_secondary_rare,   ref loot->item_loot_overkill.amount_secondary_rare,   lt.Overkill2Rare);
            setDrop(ref loot->steal_loot.item_common, ref loot->steal_loot.amount_common, lt.Steal);
            setDrop(ref loot->steal_loot.item_rare,   ref loot->steal_loot.amount_rare,   lt.StealRare);
            setDrop(ref loot->steal_loot.item_bribe,  ref loot->steal_loot.amount_bribe,  lt.Bribe);
        }
    }

    private static void setDrop(ref ushort item, ref byte amount, MonsterRow.Drop? drop)
    {
        if (drop is not { } d) return;
        item   = d.Item;
        amount = d.Amount;
    }

    private static readonly (Areas zone, MonsterRow[] monsters)[] MonsterZones =
    [
        // === DreamZanarkand ===
        (Areas.DreamZanarkand,
        [
            new(147, "Sinscale", // no escape; also in: BattleSim
                new() { HP =    150, MP =     0, Overkill =    500, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =   1 }),
            new(148, "Sinscale", // no escape; also in: BattleSim
                new() { HP =    150, MP =     0, Overkill =    500, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =   1 }),
            new(159, "Sinspawn Ammes", // no escape; also in: BattleSim
                new() { HP =   2400, MP =   400, Overkill =   1000, Str =  10, Def =   1, Mag =   7, MDef =   1, Agi =  11, Luck =  10, Eva =   0, Acc =   1 }),
            new(170, "Tanker", // Zanarkand, opening; no escape; also in: BattleSim
                new() { HP =   1500, MP =     1, Overkill =   1000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
        ]),

        // === BaajTemple ===
        (Areas.BaajTemple,
        [
            new(109, "Geosgaeno", // no escape; also in: BattleSim
                new() { HP =  49150, MP =   128, Overkill =  32767, Str =  46, Def =  50, Mag =  56, MDef =  50, Agi =  58, Luck =  15, Eva =   0, Acc =  60 }),
            new(155, "Sahagin", // Underwater Ruins; no escape; also in: BattleSim
                new() { HP =    150, MP =     5, Overkill =    200, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   6, Luck =   1, Eva =   0, Acc =  30 }),
            new(158, "Klikk", // Underwater Ruins; no escape; also in: BattleSim
                new() { HP =   2250, MP =     5, Overkill =    400, Str =  19, Def =   1, Mag =   1, MDef =   1, Agi =   5, Luck =  15, Eva =   0, Acc =  60 }),
        ]),

        // === CidShip ===
        (Areas.CidShip,
        [
            new( 68, "Piranha", // Underwater Ruins; also in: Besaid, BattleSim
                new() { HP =     75, MP =     1, Overkill =    225, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 69, "Piranha", // Underwater Ruins; also in: Besaid, BattleSim
                new() { HP =    150, MP =     2, Overkill =    225, Str =  13, Def =   1, Mag =   1, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 70, "Piranha", // Underwater Ruins; also in: Besaid, BattleSim
                new() { HP =    225, MP =     3, Overkill =    225, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(101, "Tros", // Underwater Ruins; no escape; also in: BattleSim
                new() { HP =   4400, MP =    10, Overkill =    600, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =  24 },
                elements: new() { Half = ElementFlags.WATER }),
            new(110, "Oblitzerator", // Luca Harbor; no escape; also in: BattleSim
                new() { HP =   9000, MP =    10, Overkill =    600, Str =  23, Def =   1, Mag =   1, MDef =   1, Agi =  18, Luck =   1, Eva =   0, Acc =  12 }),
            new(133, "Crane", // Luca Harbor, in the Oblitzerator fight; no escape; also in: BattleSim
                new() { HP =  98300, MP =     0, Overkill =  65535, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva = 100, Acc =  24 }),
        ]),

        // === Besaid ===
        (Areas.Besaid,
        [
            new(  9, "Dingo", // also in: Bikanel, BattleSim
                new() { HP =    190, MP =    10, Overkill =    190, Str =  17, Def =   1, Mag =   1, MDef = 120, Agi =  12, Luck =  15, Eva =   5, Acc =   1 }),
            new( 16, "Water Flan", // also in: BattleSim
                new() { HP =    470, MP =    30, Overkill =    470, Str =  10, Def = 120, Mag =  21, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new( 28, "Condor", // also in: BattleSim
                new() { HP =    140, MP =    15, Overkill =    140, Str =  16, Def =   1, Mag =   1, MDef =   1, Agi =  13, Luck =  15, Eva =  10, Acc =   1 }),
            new( 44, "Garuda", // also in: MushroomRock, BattleSim
                new() { HP =   6000, MP =    50, Overkill =    560, Str =  27, Def =   1, Mag =  56, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 51, "Phlegyas", // no escape; also in: Bevelle, BattleSim
                new() { HP =   2520, MP =    50, Overkill =   2108, Str =  33, Def =   1, Mag =  46, MDef =  20, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 68, "Piranha", // variant; base row in CidShip
                new() { HP =     75, MP =     1, Overkill =    225, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 69, "Piranha", // variant; base row in CidShip
                new() { HP =    150, MP =     2, Overkill =    225, Str =  13, Def =   1, Mag =   1, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 70, "Piranha", // variant; base row in CidShip
                new() { HP =    225, MP =     3, Overkill =    225, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(112, "Kimahri", // the game names him ???; no escape; also in: BattleSim
                new() { HP =   1500, MP =    10, Overkill =    300, Str =  17, Def =  15, Mag =  11, MDef =   5, Agi =  18, Luck =  15, Eva =   0, Acc =  12 }),
            new(144, "Kimahri Weapon", // in the Kimahri fight; no escape; also in: BattleSim
                new() { HP =   6975, MP =     1, Overkill =   4649, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(230, "Garuda", // no escape; also in: BattleSim
                new() { HP =   2100, MP =    50, Overkill =   2100, Str =  22, Def =   1, Mag =  14, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new(231, "Dingo", // copy of m009; no escape; also in: BattleSim
                new() { HP =    190, MP =    10, Overkill =    190, Str =  17, Def =   1, Mag =   1, MDef = 120, Agi =  12, Luck =  15, Eva =   5, Acc =   1 }),
            new(232, "Water Flan", // copy of m016; no escape; also in: BattleSim
                new() { HP =    480, MP =    30, Overkill =    480, Str =  10, Def = 120, Mag =  21, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(233, "Condor", // copy of m028; no escape; also in: BattleSim
                new() { HP =    140, MP =    35, Overkill =    140, Str =  16, Def =   1, Mag =   1, MDef =   1, Agi =  13, Luck =  15, Eva =  10, Acc =   1 }),
            new(334, "Dark Valefor", // no escape
                new() { HP = 1200000, MP =   999, Overkill =  99999, Str = 186, Def = 120, Mag = 255, MDef = 220, Agi = 126, Luck =  48, Eva =  10, Acc = 255 }),
        ]),

        // === ShipLiki ===
        (Areas.ShipLiki,
        [
            new(107, "Sinscale", // no escape; also in: BattleSim
                new() { HP =    500, MP =     0, Overkill =    250, Str =  19, Def =   1, Mag =   1, MDef =   1, Agi =  18, Luck =   10, Eva =   0, Acc =   1 }),
            new(113, "Sin", // no escape; also in: BattleSim
                new() { HP =   3000, MP =   100, Overkill =   1000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(114, "Sinspawn Echuilles", // no escape; also in: BattleSim
                new() { HP =   3000, MP =    20, Overkill =    400, Str =  14, Def =   1, Mag =  21, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =  18 }),
            new(115, "Sinscale", // no escape; also in: BattleSim
                new() { HP =    150, MP =     0, Overkill =    300, Str =  15, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc = 120 }),
        ]),

        // === Kilika ===
        (Areas.Kilika,
        [
            new( 22, "Dinonix", // Kilika Woods; also in: BattleSim
                new() { HP =    210, MP =    25, Overkill =    210, Str =  19, Def =   1, Mag =   1, MDef = 120, Agi =  16, Luck =  15, Eva =   5, Acc =   1 }),
            new( 31, "Killer Bee", // Kilika Woods; also in: BattleSim
                new() { HP =    165, MP =     5, Overkill =    165, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =  15, Eva =  10, Acc =   1 }),
            new( 39, "Ragora", // Kilika Woods; also in: BattleSim
                new() { HP =   1170, MP =    15, Overkill =   1170, Str =  23, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new( 77, "Yellow Element", // Kilika Woods; also in: BattleSim
                new() { HP =    450, MP =   100, Overkill =    450, Str =  10, Def = 120, Mag =  25, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(102, "Sinspawn Geneaux", // Kilika Temple; no escape; also in: BattleSim
                new() { HP =   6000, MP =    30, Overkill =    900, Str =  23, Def =   1, Mag =  22, MDef =   1, Agi =  17, Luck =   1, Eva =   0, Acc = 120 }),
            new(103, "Geneaux's Tentacle", // Kilika Temple; no escape; also in: BattleSim
                new() { HP =   1350, MP =    10, Overkill =    500, Str =  22, Def =   1, Mag =   1, MDef =   1, Agi =  15, Luck =  10, Eva =   0, Acc =  40 }),
            new(153, "Lord Ochu", // Kilika Woods; no escape; also in: BattleSim
                new() { HP =   6975, MP =    39, Overkill =    800, Str =  24, Def =   1, Mag =  32, MDef =   1, Agi =  48, Luck =  20, Eva =   0, Acc =  12 },
                loot: new()
                {
                    Drop1     = new(ItemId.ITEM_FORTUNE_SPHERE, 3), Drop1Rare     = new(ItemId.ITEM_FORTUNE_SPHERE, 3),
                    Drop2     = new(ItemId.ITEM_FORTUNE_SPHERE, 3), Drop2Rare     = new(ItemId.ITEM_FORTUNE_SPHERE, 3),
                    Overkill1 = new(ItemId.ITEM_FORTUNE_SPHERE, 3), Overkill1Rare = new(ItemId.ITEM_FORTUNE_SPHERE, 3),
                    Overkill2 = new(ItemId.ITEM_FORTUNE_SPHERE, 3), Overkill2Rare = new(ItemId.ITEM_FORTUNE_SPHERE, 3),
                }),
            new(234, "Ragora", // copy of m039; no escape; also in: BattleSim
                new() { HP =    780, MP =    15, Overkill =   1170, Str =  23, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
        ]),

        // === Luca ===
        (Areas.Luca,
        [
            new(151, "Vouivre", // Luca Stadium; no escape; also in: BattleSim
                new() { HP =    382, MP =     1, Overkill =    500, Str =  23, Def =   1, Mag =   1, MDef =   1, Agi =   4, Luck =   1, Eva =   0, Acc =  35 }),
            new(152, "Worker", // Luca Seaport; no escape; also in: BattleSim
                new() { HP =    600, MP =     1, Overkill =    600, Str =  19, Def = 100, Mag =   1, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =  21 }),
            new(156, "Sahagin Chief", // Luca Stadium; no escape; also in: BattleSim
                new() { HP =    340, MP =     5, Overkill =    340, Str =  19, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =  35 }),
            new(157, "Garuda", // Luca Stadium; no escape; also in: BattleSim
                new() { HP =   3600, MP =    10, Overkill =    500, Str =  29, Def =   1, Mag =  20, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =  28 }),
        ]),

        // === MiihenHighroad ===
        (Areas.MiihenHighroad,
        [
            new(  1, "Raldo", // also in: BattleSim
                new() { HP =    480, MP =    10, Overkill =    360, Str =  28, Def =   1, Mag =   1, MDef = 120, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new( 10, "Mi'ihen Fang", // also in: BattleSim
                new() { HP =    320, MP =    20, Overkill =    240, Str =  24, Def =   1, Mag =   1, MDef = 120, Agi =  17, Luck =  15, Eva =   5, Acc =   1 }),
            new( 17, "Thunder Flan", // also in: MushroomRock, BattleSim
                new() { HP =    900, MP =    50, Overkill =    675, Str =  12, Def = 120, Mag =  29, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 23, "Ipiria", // also in: MushroomRock, BattleSim
                new() { HP =    360, MP =    35, Overkill =    270, Str =  23, Def =   1, Mag =   1, MDef = 120, Agi =  17, Luck =  15, Eva =   7, Acc =   1 }),
            new( 35, "Floating Eye", // also in: MushroomRock, BattleSim
                new() { HP =    280, MP =   200, Overkill =    210, Str =  12, Def =   1, Mag =  31, MDef = 120, Agi =  13, Luck =  15, Eva =  11, Acc =   1 }),
            new( 55, "Dual Horn", // also in: MushroomRock, BattleSim
                new() { HP =   2812, MP =    18, Overkill =    560, Str =  32, Def =   1, Mag =   5, MDef =   1, Agi =  16, Luck =  15, Eva =   0, Acc =   1 }),
            new( 59, "Vouivre", // also in: MushroomRock, BattleSim
                new() { HP =    510, MP =    22, Overkill =    383, Str =  30, Def =   1, Mag =  36, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 78, "White Element", // also in: BattleSim
                new() { HP =    780, MP =   120, Overkill =    585, Str =  12, Def = 120, Mag =  38, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(104, "Chocobo Eater", // no escape; also in: BattleSim
                new() { HP =  20000, MP =     5, Overkill =    800, Str =  31, Def =  25, Mag =  34, MDef =  35, Agi =  36, Luck =  15, Eva =   0, Acc =  35 }),
            new(193, "Bomb", // also in: MushroomRock, BattleSim
                new() { HP =   1275, MP =    30, Overkill =    560, Str =  28, Def =   1, Mag =  34, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new(235, "Raldo", // copy of m001; no escape; also in: BattleSim
                new() { HP =    480, MP =    10, Overkill =    360, Str =  28, Def =   1, Mag =   1, MDef = 120, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(250, "Belgemine", // Belgemine's aeon duels; no escape; also in: MushroomRock, Moonflow, CalmLands, RemiemTemple, BattleSim
                new() { HP =     20, MP =     1, Overkill =     10, Str =  12, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(284, "Fist", // Belgemine's aeon; no escape; also in: BevelleTemple, RemiemTemple, BattleSim
                new() { HP =   8000, MP =   600, Overkill =   2550, Str =  23, Def =  10, Mag =  36, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   1 }),
        ]),

        // === MushroomRock ===
        (Areas.MushroomRock,
        [
            new(  2, "Bunyip", // Djose Highroad; also in: Moonflow, BattleSim
                new() { HP =   1000, MP =    15, Overkill =    600, Str =  36, Def =   1, Mag =   2, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new(  6, "Gandarewa", // also in: Moonflow, BattleSim
                new() { HP =    555, MP =   160, Overkill =    220, Str =  14, Def =   1, Mag =  46, MDef = 120, Agi =  13, Luck =  15, Eva =  12, Acc =   2 }),
            new( 11, "Garm", // Djose Highroad; also in: Moonflow, BattleSim
                new() { HP =    900, MP =    35, Overkill =    360, Str =  28, Def =   1, Mag =   2, MDef = 120, Agi =  22, Luck =  15, Eva =   7, Acc =   2 }),
            new( 17, "Thunder Flan", // variant; base row in MiihenHighroad
                new() { HP =   1125, MP =    50, Overkill =    675, Str =  14, Def = 120, Mag =  34, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new( 18, "Snow Flan", // Djose Highroad; also in: Moonflow, BattleSim
                new() { HP =   1500, MP =   120, Overkill =    900, Str =  14, Def = 120, Mag =  38, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   2 }),
            new( 23, "Ipiria", // variant; base row in MiihenHighroad
                new() { HP =    675, MP =    35, Overkill =    270, Str =  25, Def =   1, Mag =   2, MDef = 120, Agi =  18, Luck =  15, Eva =   7, Acc =   2 }),
            new( 24, "Raptor", // also in: BattleSim
                new() { HP =    750, MP =    45, Overkill =    300, Str =  30, Def =   1, Mag =   2, MDef = 120, Agi =  20, Luck =  15, Eva =   7, Acc =   2 }),
            new( 29, "Simurgh", // Djose Highroad; also in: BattleSim
                new() { HP =    750, MP =    27, Overkill =    300, Str =  23, Def =   1, Mag =   2, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   2 }),
            new( 32, "Bite Bug", // Djose Highroad; also in: Moonflow, BattleSim
                new() { HP =    750, MP =    10, Overkill =    300, Str =  23, Def =   1, Mag =   2, MDef =   1, Agi =  21, Luck =  15, Eva =  12, Acc =   2 }),
            new( 35, "Floating Eye", // variant; base row in MiihenHighroad
                new() { HP =    525, MP =   200, Overkill =    210, Str =  14, Def =   1, Mag =  36, MDef = 120, Agi =  14, Luck =  15, Eva =  11, Acc =   2 }),
            new( 44, "Garuda", // variant; base row in Besaid
                new() { HP =   8000, MP =    50, Overkill =    560, Str =  34, Def =   1, Mag =  80, MDef =   1, Agi =  42, Luck =  15, Eva =   0, Acc =   2 }),
            new( 55, "Dual Horn", // variant; base row in MiihenHighroad
                new() { HP =   4690, MP =    18, Overkill =    560, Str =  36, Def =   1, Mag =   6, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   2 }),
            new( 59, "Vouivre", // variant; base row in MiihenHighroad
                new() { HP =    960, MP =    22, Overkill =    383, Str =  33, Def =   1, Mag =  42, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new( 60, "Lamashtu", // also in: BattleSim
                new() { HP =   1035, MP =    21, Overkill =    413, Str =  37, Def =   1, Mag =  40, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new( 79, "Red Element", // also in: BattleSim
                new() { HP =   1125, MP =   130, Overkill =    675, Str =  14, Def = 120, Mag =  46, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new(117, "Sinspawn Gui", // no escape; also in: BattleSim
                new() { HP =  24000, MP =    30, Overkill =    800, Str =  42, Def =   1, Mag =  40, MDef =  30, Agi =  30, Luck =  15, Eva =   0, Acc = 160 }),
            new(160, "Head", // no escape; also in: BattleSim
                new() { HP =   8000, MP =   200, Overkill =    800, Str =  14, Def =   1, Mag =   2, MDef =   1, Agi =  45, Luck =   1, Eva =   0, Acc =   2 }),
            new(161, "Arm", // no escape; also in: BattleSim
                new() { HP =   2400, MP =     1, Overkill =    500, Str =  14, Def =   1, Mag =   2, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   2 }),
            new(185, "Basilisk", // Djose Highroad; also in: BattleSim
                new() { HP =   5060, MP =    20, Overkill =    924, Str =  24, Def =   1, Mag =  70, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =   2 }),
            new(189, "Ochu", // also in: Moonflow, BattleSim
                new() { HP =  18000, MP =    35, Overkill =    924, Str =  36, Def =   1, Mag =  28, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new(193, "Bomb", // variant; base row in MiihenHighroad
                new() { HP =   2125, MP =    30, Overkill =    560, Str =  31, Def =   1, Mag =  40, MDef =   1, Agi =  15, Luck =  15, Eva =   0, Acc =   2 }),
            new(214, "Funguar", // also in: Moonflow, BattleSim
                new() { HP =   1350, MP =    60, Overkill =    810, Str =  14, Def =   1, Mag =  52, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   2 }),
            new(250, "Belgemine", // Belgemine's aeon duels; no escape; variant; base row in MiihenHighroad
                new() { HP =     38, MP =     1, Overkill =     10, Str =  14, Def =   1, Mag =   2, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   2 }),
            new(259, "Ifrit", // Belgemine's aeon; no escape; also in: BattleSim
                new() { HP =   8750, MP =   200, Overkill =    560, Str =  30, Def =   1, Mag =  36, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =   2 }),
            new(341, "Dark Cindy", // no escape
                new() { HP = 7500000, MP =   999, Overkill =  99999, Str = 255, Def = 223, Mag = 255, MDef = 105, Agi = 255, Luck =  40, Eva =   0, Acc = 255 }),
            new(342, "Dark Sandy", // no escape
                new() { HP = 6250000, MP =   999, Overkill =  99999, Str = 255, Def = 201, Mag = 255, MDef = 168, Agi = 255, Luck =  80, Eva = 100, Acc = 255 }),
            new(343, "Dark Mindy", // no escape
                new() { HP = 5000000, MP =   999, Overkill =  99999, Str = 235, Def = 187, Mag = 255, MDef = 132, Agi = 255, Luck = 130, Eva = 240, Acc = 255 }),
        ]),

        // === Moonflow ===
        (Areas.Moonflow,
        [
            new(  2, "Bunyip", // Djose Highroad; variant; base row in MushroomRock
                new() { HP =   2000, MP =    15, Overkill =    600, Str =  41, Def =   1, Mag =   2, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new(  6, "Gandarewa", // variant; base row in MushroomRock
                new() { HP =    740, MP =   160, Overkill =    220, Str =  17, Def =   1, Mag =  46, MDef = 120, Agi =  13, Luck =  15, Eva =  12, Acc =   2 }),
            new( 11, "Garm", // Djose Highroad; variant; base row in MushroomRock
                new() { HP =   1200, MP =    35, Overkill =    360, Str =  32, Def =   1, Mag =   2, MDef = 120, Agi =  22, Luck =  15, Eva =   7, Acc =   2 }),
            new( 18, "Snow Flan", // Djose Highroad; variant; base row in MushroomRock
                new() { HP =   3000, MP =   120, Overkill =    900, Str =  17, Def = 120, Mag =  38, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   2 }),
            new( 32, "Bite Bug", // Djose Highroad; variant; base row in MushroomRock
                new() { HP =   1000, MP =    10, Overkill =    300, Str =  26, Def =   1, Mag =   2, MDef =   1, Agi =  21, Luck =  15, Eva =  12, Acc =   2 }),
            new(111, "Extractor", // no escape; also in: BattleSim
                new() { HP =  12000, MP =    10, Overkill =    600, Str =  37, Def =   1, Mag =  30, MDef =   1, Agi =  63, Luck =  15, Eva =   0, Acc =  48 }),
            new(189, "Ochu", // variant; base row in MushroomRock
                new() { HP =   7200, MP =    35, Overkill =    924, Str =  41, Def =   1, Mag =  28, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =   2 }),
            new(211, "???", // also in: Bikanel, OmegaRuins, BattleSim
                new() { HP =      2, MP =     1, Overkill =  99999, Str =  17, Def =   1, Mag =   2, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   2 }),
            new(214, "Funguar", // variant; base row in MushroomRock
                new() { HP =   2700, MP =    60, Overkill =    810, Str =  17, Def =   1, Mag =  52, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   2 }),
            new(236, "Bunyip", // copy of m002; no escape; also in: BattleSim
                new() { HP =   2000, MP =    15, Overkill =    600, Str =  41, Def =   1, Mag =   2, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   2 }),
            new(237, "???", // with the copy m236; no escape; also in: Bikanel, BattleSim
                new() { HP =      2, MP =     1, Overkill =      1, Str =  17, Def =   1, Mag =   2, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   2 }),
            new(250, "Belgemine", // Belgemine's aeon duels; no escape; variant; base row in MiihenHighroad
                new() { HP =     50, MP =     1, Overkill =     10, Str =  17, Def =   1, Mag =   2, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   2 }),
            new(285, "Ixion", // Belgemine's aeon; no escape; also in: RemiemTemple, BattleSim
                new() { HP =  12000, MP =   450, Overkill =    924, Str =  22, Def =   1, Mag =  23, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   2 }),
        ]),

        // === ThunderPlains ===
        (Areas.ThunderPlains,
        [
            new(  7, "Aerouge", // also in: BattleSim
                new() { HP =   1000, MP =   220, Overkill =    300, Str =  14, Def =   1, Mag =  32, MDef = 120, Agi =  15, Luck =  15, Eva =  13, Acc =   2 }),
            new( 25, "Melusine", // also in: BattleSim
                new() { HP =   1320, MP =    65, Overkill =    405, Str =  33, Def =   1, Mag =   2, MDef = 120, Agi =  24, Luck =  15, Eva =   8, Acc =   2 }),
            new( 36, "Buer", // also in: BattleSim
                new() { HP =   1150, MP =   250, Overkill =    345, Str =  14, Def =   1, Mag =  44, MDef = 120, Agi =  17, Luck =  15, Eva =  12, Acc =   2 }),
            new( 61, "Kusariqqu", // also in: BattleSim
                new() { HP =   2220, MP =    31, Overkill =    668, Str =  51, Def =   1, Mag =  62, MDef = 120, Agi =  10, Luck =  15, Eva =   0, Acc =   2 }),
            new( 80, "Gold Element", // also in: BattleSim
                new() { HP =   3000, MP =   180, Overkill =   1800, Str =  14, Def = 120, Mag =  64, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   2 }),
            new(181, "Iron Giant", // also in: BattleSim
                new() { HP =  10800, MP =     1, Overkill =    924, Str =  42, Def =   1, Mag =   2, MDef =   1, Agi =  30, Luck =  15, Eva =   0, Acc =   2 }),
            new(207, "Qactuar", // also in: BattleSim
                new() { HP =   2500, MP =     1, Overkill =    750, Str =  31, Def =   1, Mag =   2, MDef = 255, Agi =  21, Luck =  15, Eva =  17, Acc =   2 }),
            new(209, "Larva", // also in: BattleSim
                new() { HP =   3745, MP =  1000, Overkill =    924, Str =  19, Def =  40, Mag =  38, MDef =  45, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new(336, "Dark Ixion", // no escape
                new() { HP = 3000000, MP =   999, Overkill =  99999, Str = 255, Def = 220, Mag = 255, MDef = 188, Agi = 252, Luck =  36, Eva =   0, Acc = 255 }),
        ]),

        // === MacalaniaForest ===
        (Areas.MacalaniaForest,
        [
            new(  3, "Murussu", // also in: BattleSim
                new() { HP =   2610, MP =    20, Overkill =    870, Str =  43, Def =   1, Mag =   2, MDef = 120, Agi =  10, Luck =  15, Eva =   0, Acc =   2 }),
            new( 26, "Iguion", // also in: BattleSim
                new() { HP =   1665, MP =    70, Overkill =    555, Str =  40, Def =   1, Mag =   2, MDef = 120, Agi =  28, Luck =  15, Eva =   8, Acc =   2 }),
            new( 33, "Wasp", // also in: BattleSim
                new() { HP =   1620, MP =    30, Overkill =    540, Str =  31, Def =   1, Mag =   2, MDef =   1, Agi =  27, Luck =  15, Eva =  13, Acc =   2 }),
            new( 81, "Blue Element", // also in: BattleSim
                new() { HP =   4500, MP =   220, Overkill =   2250, Str =  16, Def = 120, Mag =  60, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new( 87, "Chimera", // also in: BattleSim
                new() { HP =  10500, MP =   130, Overkill =   1432, Str =  43, Def =   1, Mag =  49, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new(121, "Spherimorph", // no escape; also in: BattleSim
                new() { HP =  30000, MP =   100, Overkill =   2000, Str =  41, Def = 100, Mag =  63, MDef =   1, Agi =  37, Luck =  15, Eva =   0, Acc =  54 }),
            new(217, "Xiphos", // also in: BattleSim
                new() { HP =   5400, MP =     5, Overkill =   1432, Str =  35, Def =   1, Mag =   2, MDef =   1, Agi =  26, Luck =  15, Eva =   0, Acc =   2 }),
        ]),

        // === MacalaniaLake ===
        (Areas.MacalaniaLake,
        [
            new(  4, "Mafdet", // also in: MacalaniaTemple, BattleSim
                new() { HP =   3728, MP =    25, Overkill =   1065, Str =  53, Def =   1, Mag =   2, MDef = 120, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new( 12, "Snow Wolf", // also in: MacalaniaTemple, BattleSim
                new() { HP =   2100, MP =    50, Overkill =    600, Str =  38, Def =   1, Mag =   2, MDef = 120, Agi =  32, Luck =  15, Eva =   8, Acc =   2 }),
            new( 19, "Ice Flan", // also in: MacalaniaTemple, BattleSim
                new() { HP =   4725, MP =   160, Overkill =   2025, Str =  17, Def = 120, Mag =  51, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new( 37, "Evil Eye", // also in: MacalaniaTemple, BattleSim
                new() { HP =   1628, MP =   300, Overkill =    465, Str =  17, Def =   1, Mag =  63, MDef = 120, Agi =  24, Luck =  15, Eva =  13, Acc =   2 }),
            new(122, "Crawler", // no escape; also in: BattleSim
                new() { HP =  56000, MP =     1, Overkill =   4000, Str =  37, Def = 100, Mag =  47, MDef =  50, Agi =  60, Luck =  15, Eva =   0, Acc =  60 }),
            new(123, "Negator", // no escape; also in: BattleSim
                new() { HP =   3500, MP =     1, Overkill =   1000, Str =  17, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   2 }),
            new(212, "Wendigo", // no escape; also in: BattleSim
                new() { HP =  36000, MP =    32, Overkill =   1432, Str =  51, Def =   1, Mag =   2, MDef =   1, Agi =  29, Luck =  15, Eva =   0, Acc =   2 }),
            new(213, "Guado Guardian", // also in: MacalaniaTemple, BattleSim
                new() { HP =   4200, MP =   330, Overkill =   1432, Str =  17, Def =   1, Mag =  34, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   2 }),
        ]),

        // === MacalaniaTemple ===
        (Areas.MacalaniaTemple,
        [
            new(  4, "Mafdet", // Lake Macalania; variant; base row in MacalaniaLake
                new() { HP =   2485, MP =    25, Overkill =   1065, Str =  53, Def =   1, Mag =   2, MDef = 120, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new( 12, "Snow Wolf", // Lake Macalania; variant; base row in MacalaniaLake
                new() { HP =   1400, MP =    50, Overkill =    600, Str =  38, Def =   1, Mag =   2, MDef = 120, Agi =  32, Luck =  15, Eva =   8, Acc =   2 }),
            new( 19, "Ice Flan", // Lake Macalania; variant; base row in MacalaniaLake
                new() { HP =   4725, MP =   160, Overkill =   2025, Str =  17, Def = 120, Mag =  51, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new( 37, "Evil Eye", // Lake Macalania; variant; base row in MacalaniaLake
                new() { HP =   1085, MP =   300, Overkill =    465, Str =  17, Def =   1, Mag =  63, MDef = 120, Agi =  24, Luck =  15, Eva =  13, Acc =   2 }),
            new(124, "Seymour", // no escape; also in: BattleSim
                new() { HP =  31500, MP =   100, Overkill =   1400, Str =  38, Def =   1, Mag =  61, MDef =  25, Agi =  96, Luck =  15, Eva =   0, Acc = 200 }),
            new(125, "Anima", // no escape; also in: BattleSim
                new() { HP =  63000, MP =    50, Overkill =   1400, Str =  31, Def =   1, Mag =  48, MDef =   1, Agi = 120, Luck =  20, Eva =   0, Acc =  60 }),
            new(141, "Guado Guardian", // no escape; also in: BattleSim
                new() { HP =  14000, MP =    10, Overkill =   2000, Str =  22, Def =   1, Mag =  36, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc = 200 }),
            new(213, "Guado Guardian", // variant; base row in MacalaniaLake
                new() { HP =   4200, MP =   330, Overkill =   1432, Str =  17, Def =   1, Mag =  34, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   2 }),
            new(337, "Dark Shiva", // no escape
                new() { HP = 3850000, MP =   999, Overkill =  99999, Str = 255, Def = 163, Mag = 255, MDef = 255, Agi = 255, Luck =  73, Eva =   0, Acc = 255 }),
        ]),

        // === Bikanel ===
        (Areas.Bikanel,
        [
            new(  9, "Dingo", // no escape; variant; base row in Besaid
                new() { HP =    750, MP =    10, Overkill =    188, Str =  28, Def =   1, Mag =   2, MDef = 120, Agi =  17, Luck =  15, Eva =   5, Acc =   2 }),
            new( 13, "Sand Wolf", // also in: BattleSim
                new() { HP =   2700, MP =    55, Overkill =    675, Str =  45, Def =   1, Mag =   2, MDef = 120, Agi =  39, Luck =  15, Eva =   9, Acc =   2 }),
            new( 30, "Alcyone", // also in: BattleSim
                new() { HP =   2580, MP =    42, Overkill =    645, Str =  33, Def =   1, Mag =   2, MDef =   1, Agi =  44, Luck =  15, Eva =  15, Acc =   2 }),
            new( 45, "Zu", // also in: BattleSim
                new() { HP =  36000, MP =    50, Overkill =   1432, Str =  56, Def =  20, Mag =  92, MDef =  20, Agi =  34, Luck =  15, Eva =   0, Acc =   2 }),
            new( 46, "Sand Worm", // also in: BattleSim
                new() { HP =  90000, MP =   100, Overkill =   1432, Str =  46, Def =   5, Mag =  60, MDef =   5, Agi =  18, Luck =  15, Eva =   0, Acc =   2 }),
            new( 62, "Mushussu", // also in: BattleSim
                new() { HP =   4080, MP =    38, Overkill =   1020, Str =  69, Def =   1, Mag =  86, MDef = 120, Agi =  15, Luck =  15, Eva =   0, Acc =   2 }),
            new( 91, "Mech Guard", // also in: BattleSim
                new() { HP =   5120, MP =     1, Overkill =   1432, Str =  49, Def =   1, Mag =   2, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   2 }),
            new( 96, "Mech Gunner", // also in: BattleSim
                new() { HP =  11200, MP =     1, Overkill =   1432, Str =  60, Def =  10, Mag =   2, MDef =  10, Agi =  10, Luck =  15, Eva =   0, Acc =   2 }),
            new(208, "Cactuar", // also in: BattleSim
                new() { HP =   3200, MP =     1, Overkill =   1200, Str =  45, Def =   1, Mag =   2, MDef = 255, Agi =  41, Luck =  15, Eva =  20, Acc =   2 }),
            new(211, "???", // variant; base row in Moonflow
                new() { HP =      2, MP =     1, Overkill =  99999, Str =  18, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(221, "Sandragora", // no escape; also in: BattleSim
                new() { HP =  25500, MP =     3, Overkill =   1432, Str =  63, Def =   1, Mag =   2, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   2 }),
            new(237, "???", // in the Zu fight (m238); no escape; variant; base row in Moonflow
                new() { HP =      2, MP =     1, Overkill =      1, Str =  18, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(238, "Zu", // no escape; also in: BattleSim
                new() { HP =  24000, MP =    50, Overkill =  12000, Str =  57, Def =  20, Mag =  79, MDef =  20, Agi =  14, Luck =  15, Eva =   0, Acc =   2 }),
            new(335, "Dark Ifrit", // no escape
                new() { HP = 2800000, MP =   999, Overkill =  99999, Str = 255, Def = 173, Mag = 255, MDef = 163, Agi = 211, Luck =  27, Eva =   8, Acc = 255 }),
        ]),

        // === AlBhedHome ===
        (Areas.AlBhedHome,
        [
            new(222, "Guado Guardian", // also in: BattleSim, TestToriyama
                new() { HP =  10400, MP =   600, Overkill =   1432, Str =  18, Def =   1, Mag =  63, MDef =   1, Agi =  34, Luck =  15, Eva =   0, Acc =   2 }),
            new(225, "Evil Eye", // also in: Airship, BattleSim, TestToriyama
                new() { HP =   1720, MP =   310, Overkill =    645, Str =  18, Def =   1, Mag =  66, MDef = 120, Agi =  29, Luck =  15, Eva =  13, Acc =   2 }),
            new(226, "Bomb", // also in: Airship, BattleSim, TestToriyama
                new() { HP =   8800, MP =    45, Overkill =   1432, Str =  40, Def =   1, Mag =  44, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   2 }),
            new(227, "Chimera", // also in: BattleSim, TestToriyama
                new() { HP =  36000, MP =   200, Overkill =   1432, Str =  58, Def =   1, Mag =  66, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   2 }),
            new(228, "Dual Horn", // also in: Airship, BattleSim, TestToriyama
                new() { HP =  15180, MP =    22, Overkill =   1432, Str =  52, Def =   1, Mag =  21, MDef =   1, Agi =  29, Luck =  15, Eva =   0, Acc =   2 }),
        ]),

        // === Airship ===
        (Areas.Airship,
        [
            new(119, "Evrae", // no escape; also in: BattleSim
                new() { HP = 128000, MP =   500, Overkill =   2000, Str =  65, Def =   1, Mag =  57, MDef =   1, Agi =  34, Luck =  15, Eva =   0, Acc = 220 }),
            new(149, "Cid", // in the Evrae and fins fights; no escape; also in: SinBattle, BattleSim
                new() { HP =   1640, MP =     1, Overkill =      1, Str =  18, Def =   1, Mag =   2, MDef =   1, Agi =  27, Luck =   1, Eva =   0, Acc =   2 }),
            new(225, "Evil Eye", // variant; base row in AlBhedHome
                new() { HP =   1720, MP =   310, Overkill =    645, Str =  18, Def =   1, Mag =  66, MDef = 120, Agi =  29, Luck =  15, Eva =  13, Acc =   2 }),
            new(226, "Bomb", // variant; base row in AlBhedHome
                new() { HP =   8800, MP =    45, Overkill =   1432, Str =  40, Def =   1, Mag =  44, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   2 }),
            new(228, "Dual Horn", // variant; base row in AlBhedHome
                new() { HP =  15180, MP =    22, Overkill =   1432, Str =  52, Def =   1, Mag =  21, MDef =   1, Agi =  29, Luck =  15, Eva =   0, Acc =   2 }),
            new(255, "Magic Urn", // no escape; also in: Bevelle, CalmLands, BattleSim
                new() { HP = 3999995, MP =  9999, Overkill = 999999, Str =  18, Def = 255, Mag =   2, MDef = 255, Agi =   2, Luck =   1, Eva =   0, Acc =   2 }),
            new(344, "Penance", // no escape
                new() { HP = 48000000, MP =   999, Overkill =  99999, Str = 255, Def = 240, Mag = 255, MDef = 200, Agi = 255, Luck =  10, Eva =   0, Acc = 255 }),
            new(345, "Right Arm", // no escape
                new() { HP = 2000000, MP =   999, Overkill =  99999, Str = 255, Def = 200, Mag = 255, MDef = 200, Agi = 255, Luck =  10, Eva = 120, Acc = 255 }),
            new(346, "Left Arm", // no escape
                new() { HP = 2000000, MP =   999, Overkill =  99999, Str = 255, Def = 200, Mag = 255, MDef = 200, Agi = 255, Luck =  10, Eva = 120, Acc = 255 }),
        ]),

        // === Bevelle ===
        (Areas.Bevelle,
        [
            new( 42, "Sahagin", // Via Purifico (Tidus, Wakka, Rikku); also in: BattleSim
                new() { HP =   1710, MP =    20, Overkill =    570, Str =  40, Def =   1, Mag =   2, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   2 }),
            new( 51, "Phlegyas", // Via Purifico (Tidus, Wakka, Rikku); variant; base row in Besaid
                new() { HP =   7560, MP =    50, Overkill =   2108, Str =  53, Def =   1, Mag =  93, MDef =  20, Agi =  22, Luck =  15, Eva =   0, Acc =   2 }),
            new( 53, "Remora", // Via Purifico (Tidus, Wakka, Rikku); also in: BattleSim
                new() { HP =   6000, MP =    22, Overkill =   2108, Str =  42, Def =  30, Mag =  66, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   2 }),
            new( 58, "Octopus", // Via Purifico (Tidus, Wakka, Rikku); also in: BattleSim
                new() { HP =   9000, MP =     1, Overkill =   2108, Str =  45, Def =   1, Mag =  14, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =   2 }),
            new(120, "Evrae Altana", // Via Purifico (Tidus, Wakka, Rikku); no escape; also in: BattleSim
                new() { HP =  73730, MP =   200, Overkill =   2000, Str =  65, Def =   1, Mag =  76, MDef =   1, Agi =  45, Luck =  15, Eva =   0, Acc = 240 }),
            new(126, "Seymour Natus", // Highbridge; no escape; also in: BattleSim
                new() { HP = 162000, MP =   200, Overkill =   3500, Str =  61, Def =   1, Mag =  44, MDef =   1, Agi =  38, Luck =  15, Eva =   0, Acc = 240 }),
            new(127, "Mortibody", // Highbridge, in the Seymour Natus fight; no escape; also in: BattleSim
                new() { HP =  18000, MP =    50, Overkill =  36000, Str =  45, Def =  50, Mag =  56, MDef =   1, Agi =  50, Luck =  20, Eva =   0, Acc = 240 }),
            new(162, "Gate Lock", // Via Purifico, in the Evrae Altana fight; no escape; also in: BattleSim
                new() { HP =   2250, MP =     1, Overkill =   2000, Str =  19, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   2 }),
            new(171, "Gate Lock", // Via Purifico, in the Evrae Altana fight; no escape; also in: BattleSim
                new() { HP =   2250, MP =     1, Overkill =   2000, Str =  19, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   2 }),
            new(191, "YAT-99", // Bevelle; also in: BevelleTemple, BattleSim
                new() { HP =  12150, MP =     1, Overkill =   2108, Str =  56, Def =   1, Mag =  52, MDef = 120, Agi =  16, Luck =  15, Eva =   0, Acc =   2 }),
            new(195, "YKT-63", // Bevelle; also in: BevelleTemple, BattleSim
                new() { HP =  18900, MP =     1, Overkill =   2108, Str =  54, Def =   1, Mag =   1, MDef =  60, Agi =  40, Luck =  15, Eva =   0, Acc =   2 }),
            new(199, "Warrior Monk", // Bevelle; also in: BevelleTemple, BattleSim
                new() { HP =   6300, MP =    20, Overkill =   2100, Str =  41, Def =   1, Mag =  56, MDef =   1, Agi =  31, Luck =  15, Eva =   0, Acc =   2 }),
            new(255, "Magic Urn", // no escape; variant; base row in Airship
                new() { HP = 4499995, MP =  9999, Overkill = 999999, Str =  19, Def = 255, Mag =   2, MDef = 255, Agi =   2, Luck =   1, Eva =   0, Acc =   2 }),
            new(264, "Fire Rifle", // also in: BevelleTemple, ZanarkandDome, BattleSim
                new() { HP =      1, MP =     1, Overkill =      1, Str =  19, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
        ]),

        // === BevelleTemple ===
        (Areas.BevelleTemple,
        [
            new( 43, "Sahagin", // Via Purifico (Yuna); also in: BattleSim
                new() { HP =   6210, MP =    20, Overkill =   2070, Str =  57, Def =  15, Mag =  67, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   2 }),
            new(191, "YAT-99", // Bevelle; variant; base row in Bevelle
                new() { HP =  12150, MP =     1, Overkill =   2108, Str =  70, Def =   1, Mag =  64, MDef = 120, Agi =  16, Luck =  15, Eva =   0, Acc =   2 }),
            new(195, "YKT-63", // Bevelle; variant; base row in Bevelle
                new() { HP =  18900, MP =     1, Overkill =   2108, Str =  54, Def =   1, Mag =   2, MDef =  60, Agi =  30, Luck =  15, Eva =   0, Acc =   2 }),
            new(197, "Warrior Monk", // Bevelle; also in: BattleSim
                new() { HP =   6300, MP =    20, Overkill =   2100, Str =  41, Def =   1, Mag =  56, MDef =   1, Agi =  34, Luck =  15, Eva =   0, Acc =   2 }),
            new(199, "Warrior Monk", // Bevelle; variant; base row in Bevelle
                new() { HP =   6300, MP =    20, Overkill =   2100, Str =  41, Def =   1, Mag =  56, MDef =   1, Agi =  31, Luck =  15, Eva =   0, Acc =   2 }),
            new(241, "Aqua Flan", // Via Purifico (Yuna); also in: BattleSim
                new() { HP =   9110, MP =     1, Overkill =   3038, Str =  19, Def = 100, Mag =  62, MDef =   1, Agi =  16, Luck =  15, Eva =   0, Acc =   2 }),
            new(243, "Maze Larva", // Via Purifico (Yuna); also in: BattleSim
                new() { HP =  10000, MP =  1111, Overkill =   2108, Str =  26, Def =  40, Mag =  74, MDef =  45, Agi =  25, Luck =  15, Eva =   0, Acc =   2 }),
            new(245, "Cave Iguion", // Via Purifico (Yuna); also in: BattleSim
                new() { HP =   2475, MP =     1, Overkill =    825, Str =  49, Def =   1, Mag =   2, MDef = 120, Agi =  38, Luck =  15, Eva =   9, Acc =   2 }),
            new(246, "Swamp Mafdet", // Via Purifico (Yuna); also in: BattleSim
                new() { HP =   3825, MP =     1, Overkill =   1275, Str =  61, Def =   1, Mag =   2, MDef = 120, Agi =  11, Luck =  15, Eva =   0, Acc =   2 }),
            new(247, "Bat Eye", // Via Purifico (Yuna); also in: BattleSim
                new() { HP =   1710, MP =   280, Overkill =    570, Str =  19, Def =   1, Mag =  82, MDef = 120, Agi =  29, Luck =  15, Eva =  13, Acc =   2 }),
            new(248, "Isaaru", // Isaaru's aeon fights; no escape; also in: BattleSim
                new() { HP =     45, MP =     1, Overkill =     10, Str =  19, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(254, "Wing", // Isaaru's Pterya; no escape; also in: RemiemTemple, BattleSim
                new() { HP =  54000, MP =  1000, Overkill =   2550, Str =  52, Def =  10, Mag =  62, MDef =  10, Agi =  57, Luck =  15, Eva =   0, Acc =   2 }),
            new(263, "Rifle", // also in: ZanarkandDome, BattleSim
                new() { HP =      1, MP =     1, Overkill =      1, Str =  19, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(264, "Fire Rifle", // variant; base row in Bevelle
                new() { HP =      1, MP =     1, Overkill =      1, Str =  19, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(284, "Fist", // Isaaru's Grothia; no escape; variant; base row in MiihenHighroad
                new() { HP =  36000, MP =   600, Overkill =   2550, Str =  54, Def =  10, Mag =  72, MDef =   1, Agi =  48, Luck =  15, Eva =   0, Acc =   2 }),
            new(287, "Sword", // Isaaru's Spathi; no escape; also in: RemiemTemple, BattleSim
                new() { HP =  90000, MP =  1500, Overkill =   2550, Str =  72, Def =   1, Mag = 131, MDef =   1, Agi =  54, Luck =  15, Eva =   0, Acc =   2 }),
        ]),

        // === CalmLands ===
        (Areas.CalmLands,
        [
            new(  5, "Shred", // also in: BattleSim, TestToriyama
                new() { HP =  14625, MP =    30, Overkill =   2925, Str =  58, Def =   1, Mag =   1, MDef = 180, Agi =  19, Luck =  15, Eva =   0, Acc =   3 }),
            new(  8, "Imp", // Cavern of the Stolen Fayth; also in: MtGagazet, BattleSim
                new() { HP =   6600, MP =   300, Overkill =   1320, Str =  15, Def =   1, Mag =  47, MDef = 180, Agi =  46, Luck =  15, Eva =  16, Acc =   3 }),
            new( 14, "Skoll", // also in: BattleSim, TestToriyama
                new() { HP =   7500, MP =    60, Overkill =   1500, Str =  47, Def =   1, Mag =   1, MDef = 180, Agi =  53, Luck =  15, Eva =  10, Acc =   3 }),
            new( 20, "Flame Flan", // also in: BattleSim, TestToriyama
                new() { HP =  11250, MP =   200, Overkill =   2250, Str =  15, Def = 180, Mag =  37, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   3 }),
            new( 27, "Yowie", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =   6750, MP =    95, Overkill =   1350, Str =  44, Def =   1, Mag =   1, MDef = 180, Agi =  55, Luck =  15, Eva =  10, Acc =   3 }),
            new( 34, "Nebiros", // also in: BattleSim, TestToriyama
                new() { HP =   5250, MP =    65, Overkill =   1050, Str =  41, Def =   1, Mag =   1, MDef =   1, Agi =  42, Luck =  15, Eva =  16, Acc =   3 }),
            new( 48, "Defender", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  60000, MP =     1, Overkill =   4060, Str =  66, Def =   1, Mag =   9, MDef =   1, Agi =  21, Luck =  15, Eva =   0, Acc =   3 }),
            new( 50, "Ghost", // Cavern of the Stolen Fayth; also in: BattleSim, TestToriyama
                new() { HP =  29997, MP =   350, Overkill =   4060, Str =  15, Def = 120, Mag =  62, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new( 56, "Valaha", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  43500, MP =    29, Overkill =   4060, Str =  60, Def =   1, Mag =  39, MDef =   1, Agi =  44, Luck =  15, Eva =   0, Acc =   3 }),
            new( 63, "Nidhogg", // Cavern of the Stolen Fayth; also in: MtGagazet, BattleSim
                new() { HP =  10000, MP =    46, Overkill =   3000, Str =  71, Def =   1, Mag =  94, MDef = 180, Agi =  19, Luck =  15, Eva =   0, Acc =   3 }),
            new( 64, "Malboro", // Cavern of the Stolen Fayth; also in: BattleSim, TestToriyama
                new() { HP = 135000, MP =     1, Overkill =   4060, Str =  53, Def =   1, Mag =  60, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   3 }),
            new( 66, "Ogre", // also in: BattleSim, TestToriyama
                new() { HP =  28200, MP =     3, Overkill =   4060, Str =  47, Def =   1, Mag =   1, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
            new( 82, "Dark Element", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  13500, MP =   280, Overkill =   2700, Str =  15, Def = 190, Mag =  56, MDef =   1, Agi =  21, Luck =  15, Eva =   0, Acc =   3 }),
            new( 84, "Epaaj", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  43500, MP =    25, Overkill =   4060, Str =  47, Def =  20, Mag =   1, MDef =  20, Agi =  53, Luck =  15, Eva =   0, Acc =   3 }),
            new( 88, "Chimera Brain", // also in: BattleSim, TestToriyama
                new() { HP =  29400, MP =   250, Overkill =   4060, Str =  52, Def =  10, Mag =  60, MDef =  10, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new( 89, "Coeurl", // also in: BattleSim, TestToriyama
                new() { HP =  18000, MP =   480, Overkill =   4060, Str =  63, Def =   1, Mag =  55, MDef =  40, Agi =  34, Luck =  15, Eva =   0, Acc =   3 }),
            new( 92, "Mech Scouter", // also in: BattleSim, TestToriyama
                new() { HP =  13750, MP =     1, Overkill =   4125, Str =  50, Def =   1, Mag =   1, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new( 93, "Mech Scouter", // also in: BattleSim, TestToriyama
                new() { HP =  13750, MP =     1, Overkill =   4125, Str =  50, Def =   1, Mag =   1, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new( 97, "Mech Hunter", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  27500, MP =     1, Overkill =   4060, Str =  60, Def =  10, Mag =   1, MDef =  10, Agi =  15, Luck =  15, Eva =   0, Acc =   3 }),
            new(116, "Sinscale", // Cavern of the Stolen Fayth, in the Dark Yojimbo fights; no escape; also in: InsideSin, BattleSim
                new() { HP =    750, MP =     1, Overkill =    300, Str =  20, Def =   1, Mag =   1, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =  78 }),
            new(186, "Anacondaur", // also in: BattleSim, TestToriyama
                new() { HP =  29000, MP =    70, Overkill =   4060, Str =  45, Def =   1, Mag =  64, MDef =   1, Agi =  30, Luck =  15, Eva =   0, Acc =   3 }),
            new(202, "Magic Urn", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP = 4999995, MP =  9999, Overkill = 999999, Str =  15, Def = 255, Mag =  75, MDef = 255, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(215, "Thorn", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  20400, MP =   120, Overkill =   4060, Str =  15, Def =   1, Mag =  47, MDef =   1, Agi =  15, Luck =  15, Eva =   0, Acc =   3 }),
            new(223, "Tonberry", // Cavern of the Stolen Fayth; also in: BattleSim
                new() { HP =  67500, MP =     1, Overkill =   4060, Str =  66, Def =  10, Mag =  81, MDef =  10, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new(229, "Defender X", // no escape; also in: BattleSim
                new() { HP = 160000, MP =     1, Overkill =   4060, Str =  58, Def =  30, Mag =   9, MDef =   1, Agi =  38, Luck =  15, Eva =   0, Acc =   3 }),
            new(249, "Mira", // in the Yojimbo fight; no escape; also in: BattleSim
                new() { HP =     75, MP =     1, Overkill =     10, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =   2, Luck =  15, Eva =   2, Acc =  26 }),
            new(250, "Belgemine", // Belgemine's aeon duels; no escape; variant; base row in MiihenHighroad
                new() { HP =     75, MP =     1, Overkill =     10, Str =  15, Def =   1, Mag =   1, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   3 }),
            new(255, "Magic Urn", // Cavern of the Stolen Fayth; variant; base row in Airship
                new() { HP = 4999995, MP =  9999, Overkill = 999999, Str =  15, Def = 255, Mag =   1, MDef = 255, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(266, "Koma Inu", // in the Yojimbo fight; no escape; also in: RemiemTemple, BattleSim
                new() { HP =      8, MP =     1, Overkill =      1, Str =  42, Def =   1, Mag =   1, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   3 }),
            new(286, "Shiva", // Belgemine's aeon; no escape; also in: RemiemTemple, BattleSim
                new() { HP =  45000, MP =   900, Overkill =   1432, Str =  43, Def = 180, Mag =  60, MDef = 180, Agi =  80, Luck =  15, Eva =   0, Acc =  30 }),
            new(288, "Yojimbo", // Cavern of the Stolen Fayth; no escape; also in: RemiemTemple, BattleSim
                new() { HP = 165000, MP =  2000, Overkill =   4060, Str =  56, Def =  80, Mag =  66, MDef =   1, Agi =  61, Luck =  15, Eva =   0, Acc =   3 }),
            new(340, "Dark Yojimbo", // Cavern of the Stolen Fayth; no escape
                new() { HP = 8000000, MP =   999, Overkill =  99999, Str = 255, Def = 210, Mag = 248, MDef = 144, Agi = 255, Luck = 114, Eva =   0, Acc = 255 }),
        ]),

        // === RemiemTemple ===
        (Areas.RemiemTemple,
        [
            new(250, "Belgemine", // Belgemine's aeon duels; no escape; variant; base row in MiihenHighroad
                new() { HP =     50, MP =     1, Overkill =     10, Str =  20, Def =   1, Mag =   3, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   3 }),
            new(254, "Wing", // Belgemine's aeon; no escape; variant; base row in BevelleTemple
                new() { HP =  60000, MP =  1000, Overkill =   2550, Str =  43, Def =  10, Mag =  54, MDef =  10, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new(265, "Anima", // Belgemine's aeon; no escape; also in: BattleSim
                new() { HP = 270000, MP =  3000, Overkill =  54000, Str =  79, Def =   1, Mag = 180, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc =   3 }),
            new(266, "Koma Inu", // in the Yojimbo fight; no escape; variant; base row in CalmLands
                new() { HP =      1, MP =     1, Overkill =      1, Str =  53, Def =   1, Mag =   3, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   3 }),
            new(284, "Fist", // Belgemine's aeon; no escape; variant; base row in MiihenHighroad
                new() { HP =  40000, MP =   600, Overkill =   2550, Str =  49, Def =  10, Mag =  63, MDef =   1, Agi =  34, Luck =  15, Eva =   0, Acc =   3 }),
            new(285, "Ixion", // Belgemine's aeon; no escape; variant; base row in Moonflow
                new() { HP =  30000, MP =   450, Overkill =    924, Str =  47, Def =   1, Mag =  69, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
            new(286, "Shiva", // Belgemine's aeon; no escape; variant; base row in CalmLands
                new() { HP =  75000, MP =   900, Overkill =   1432, Str =  43, Def = 180, Mag =  60, MDef = 180, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new(287, "Sword", // Belgemine's aeon; no escape; variant; base row in BevelleTemple
                new() { HP = 100000, MP =  1500, Overkill =   2550, Str =  65, Def =   1, Mag = 114, MDef =   1, Agi =  38, Luck =  15, Eva =   0, Acc =   3 }),
            new(288, "Yojimbo", // Belgemine's aeon; no escape; variant; base row in CalmLands
                new() { HP = 165000, MP =  2000, Overkill =   4060, Str =  71, Def =  80, Mag = 105, MDef =   1, Agi =  61, Luck =  15, Eva =   0, Acc =   3 }),
            new(289, "Sandy", // Belgemine's aeon; no escape; also in: BattleSim
                new() { HP = 175000, MP =  3000, Overkill =  35000, Str =  73, Def =   1, Mag =  54, MDef =   1, Agi =  46, Luck =  15, Eva =   0, Acc =   3 }),
            new(290, "Cindy", // Belgemine's aeon; no escape; also in: BattleSim
                new() { HP = 240000, MP =  8000, Overkill =  48000, Str = 100, Def =   1, Mag = 114, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc =   3 }),
            new(291, "Mindy", // Belgemine's aeon; no escape; also in: BattleSim
                new() { HP = 100000, MP =  7000, Overkill =  20000, Str =  45, Def =   1, Mag =  84, MDef =   1, Agi =  38, Luck =  15, Eva =   0, Acc =   3 }),
        ]),

        // === MtGagazet ===
        (Areas.MtGagazet,
        [
            new(  8, "Imp", // variant; base row in CalmLands
                new() { HP =   2640, MP =   300, Overkill =   1320, Str =  16, Def =   1, Mag =  55, MDef = 180, Agi =  48, Luck =  15, Eva =  16, Acc =   3 }),
            new( 15, "Bandersnatch", // also in: BattleSim
                new() { HP =   5400, MP =    75, Overkill =   2700, Str =  55, Def =   1, Mag =   2, MDef = 180, Agi =  64, Luck =  15, Eva =  11, Acc =   3 }),
            new( 21, "Dark Flan", // also in: ZanarkandRuins, BattleSim
                new() { HP =  38400, MP =   250, Overkill =  19200, Str =  16, Def = 220, Mag =  67, MDef = 200, Agi =  22, Luck =  15, Eva =   0, Acc =   3 }),
            new( 38, "Ahriman", // also in: ZanarkandRuins, InsideSin, BattleSim
                new() { HP =   8400, MP =   400, Overkill =   4200, Str =  16, Def =   1, Mag =  84, MDef = 180, Agi =  48, Luck =  15, Eva =  18, Acc =   3 }),
            new( 40, "Grat", // also in: BattleSim
                new() { HP =  12000, MP =    25, Overkill =   6000, Str =  49, Def =  50, Mag =   2, MDef =  50, Agi =  24, Luck =  15, Eva =   0, Acc =   3 }),
            new( 52, "Achelous", // also in: BattleSim
                new() { HP =  15300, MP =    85, Overkill =   7500, Str =  57, Def =  10, Mag = 116, MDef =  20, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new( 54, "Maelspike", // also in: BattleSim
                new() { HP =  30000, MP =    35, Overkill =   7500, Str =  69, Def =  50, Mag =  73, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc =   3 }),
            new( 57, "Grendel", // also in: ZanarkandRuins, BattleSim
                new() { HP =  28500, MP =    62, Overkill =   6972, Str =  61, Def =  50, Mag =  51, MDef =   1, Agi =  62, Luck =  15, Eva =   0, Acc =   3 }),
            new( 63, "Nidhogg", // variant; base row in CalmLands
                new() { HP =   6000, MP =    46, Overkill =   3000, Str =  74, Def =   1, Mag = 111, MDef = 180, Agi =  20, Luck =  15, Eva =   0, Acc =   3 }),
            new( 67, "Bashura", // also in: ZanarkandRuins, BattleSim
                new() { HP =  51000, MP =     5, Overkill =   6972, Str =  59, Def =  45, Mag =   2, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
            new( 71, "Splasher", // also in: BattleSim
                new() { HP =    600, MP =     2, Overkill =    900, Str =  44, Def =   1, Mag =   2, MDef =   1, Agi =  40, Luck =  15, Eva =  10, Acc =   3 }),
            new( 72, "Splasher", // also in: BattleSim
                new() { HP =   1200, MP =     4, Overkill =    900, Str =  46, Def =   1, Mag =   2, MDef =   1, Agi =  34, Luck =  15, Eva =   8, Acc =   3 }),
            new( 73, "Splasher", // also in: BattleSim
                new() { HP =   1800, MP =     6, Overkill =    900, Str =  47, Def =   1, Mag =   2, MDef =   1, Agi =  30, Luck =  15, Eva =   6, Acc =   3 }),
            new( 85, "Behemoth", // also in: ZanarkandRuins, BattleSim
                new() { HP =  69000, MP =   480, Overkill =   6972, Str =  74, Def =   1, Mag =  82, MDef =   1, Agi =  46, Luck =  15, Eva =   0, Acc =   3 }),
            new( 94, "Mech Leader", // also in: BattleSim
                new() { HP =  11100, MP =     1, Overkill =   5550, Str =  53, Def =   5, Mag =  62, MDef =   5, Agi =  38, Luck =  15, Eva =   0, Acc =   3 }),
            new( 98, "Mech Defender", // also in: BattleSim
                new() { HP =  26100, MP =     1, Overkill =   5384, Str =  69, Def =  15, Mag =   2, MDef =  10, Agi =  14, Luck =  15, Eva =   0, Acc =   3 }),
            new(128, "Sanctuary Keeper", // no escape; also in: BattleSim
                new() { HP = 120000, MP =   256, Overkill =   6400, Str =  64, Def = 100, Mag =  76, MDef = 100, Agi =  64, Luck =  15, Eva =   0, Acc = 140 }),
            new(134, "Biran Ronso", // no escape; also in: BattleSim
                new() { HP =  29995, MP =   200, Overkill =   2500, Str =  43, Def =  30, Mag =  67, MDef =  10, Agi =  64, Luck =  15, Eva =   0, Acc = 255 }),
            new(135, "Yenke Ronso", // no escape; also in: BattleSim
                new() { HP =  29995, MP =   200, Overkill =   2500, Str =  43, Def =  30, Mag =  67, MDef =  10, Agi =  64, Luck =  15, Eva =   0, Acc = 255 }),
            new(142, "Seymour Flux", // no escape; also in: BattleSim
                new() { HP = 210000, MP =   512, Overkill =   3500, Str =  44, Def =  40, Mag =  25, MDef =  40, Agi =  76, Luck =  15, Eva =   0, Acc = 255 }),
            new(143, "Mortiorchis", // in the Seymour Flux fight; no escape; also in: BattleSim
                new() { HP =  12000, MP =   512, Overkill =  36000, Str =  69, Def = 100, Mag =  89, MDef =   1, Agi =  76, Luck =  15, Eva =   0, Acc = 255 }),
            new(190, "Mandragora", // also in: ZanarkandRuins, BattleSim
                new() { HP =  93000, MP =   120, Overkill =   5384, Str =  59, Def =  12, Mag =  94, MDef =  15, Agi =  28, Luck =  15, Eva =   0, Acc =   3 }),
            new(194, "Grenade", // also in: BattleSim
                new() { HP =  22500, MP =    63, Overkill =   5384, Str =  45, Def =   1, Mag =  53, MDef = 150, Agi =  34, Luck =  15, Eva =   0, Acc =   3 }),
            new(339, "Dark Anima", // no escape
                new() { HP = 24000000, MP =   999, Overkill =  99999, Str = 255, Def = 230, Mag = 255, MDef = 255, Agi = 255, Luck =  85, Eva =   0, Acc = 255 }),
        ]),

        // === ZanarkandRuins ===
        (Areas.ZanarkandRuins,
        [
            new( 21, "Dark Flan", // variant; base row in MtGagazet
                new() { HP =  38400, MP =   250, Overkill =  19200, Str =  16, Def = 220, Mag =  67, MDef = 200, Agi =  22, Luck =  15, Eva =   0, Acc =   3 }),
            new( 38, "Ahriman", // variant; base row in MtGagazet
                new() { HP =   8400, MP =   400, Overkill =   4200, Str =  16, Def =   1, Mag =  84, MDef = 180, Agi =  48, Luck =  15, Eva =  18, Acc =   3 }),
            new( 57, "Grendel", // variant; base row in MtGagazet
                new() { HP =  28500, MP =    62, Overkill =   6972, Str =  70, Def =  50, Mag =  51, MDef =   1, Agi =  62, Luck =  15, Eva =   0, Acc =   3 }),
            new( 67, "Bashura", // variant; base row in MtGagazet
                new() { HP =  51000, MP =     5, Overkill =   6972, Str =  59, Def =  45, Mag =   2, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
            new( 85, "Behemoth", // variant; base row in MtGagazet
                new() { HP =  69000, MP =   480, Overkill =   6972, Str =  74, Def =   1, Mag =  82, MDef =   1, Agi =  46, Luck =  15, Eva =   0, Acc =   3 }),
            new(190, "Mandragora", // variant; base row in MtGagazet
                new() { HP =  93000, MP =   120, Overkill =   5384, Str =  59, Def =  12, Mag = 103, MDef =  15, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
        ]),

        // === ZanarkandDome ===
        (Areas.ZanarkandDome,
        [
            new( 49, "Defender Z", // also in: OmegaRuins, BattleSim
                new() { HP = 126900, MP =     1, Overkill =   8848, Str =  77, Def =  70, Mag =  11, MDef =  70, Agi =  25, Luck =  15, Eva =   0, Acc =   2 }),
            new(129, "Spectral Keeper", // no escape; also in: BattleSim
                new() { HP = 156000, MP =   500, Overkill =   8000, Str =  57, Def = 100, Mag =   2, MDef = 100, Agi =  54, Luck =  15, Eva =   0, Acc =  14 }),
            new(130, "Yunalesca", // no escape; also in: BattleSim
                new() { HP = 396000, MP =   500, Overkill =  10000, Str =  35, Def =  50, Mag = 110, MDef =  50, Agi =  60, Luck =  20, Eva =   0, Acc =   2 }),
            new(146, "Circle", // in the Spectral Keeper fight; no escape; also in: BattleSim
                new() { HP =  30000, MP =     1, Overkill =  10000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   2 }),
            new(192, "YAT-97", // also in: BattleSim
                new() { HP =  11100, MP =     1, Overkill =   5550, Str =  74, Def =   1, Mag =  84, MDef = 120, Agi =  18, Luck =  15, Eva =   0, Acc =   2 }),
            new(196, "YKT-11", // also in: BattleSim
                new() { HP =  18600, MP =     1, Overkill =   8848, Str =  59, Def =   1, Mag =   2, MDef =  60, Agi =  38, Luck =  15, Eva =   0, Acc =   2 }),
            new(198, "Fallen Monk", // also in: BattleSim
                new() { HP =   9900, MP =     1, Overkill =   4950, Str =  48, Def =  40, Mag =  73, MDef =  40, Agi =  40, Luck =  15, Eva =   0, Acc =   2 }),
            new(200, "Fallen Monk", // also in: BattleSim
                new() { HP =   9900, MP =     1, Overkill =   4950, Str =  48, Def =  40, Mag =  73, MDef =  40, Agi =  33, Luck =  15, Eva =   0, Acc =   2 }),
            new(263, "Rifle", // variant; base row in BevelleTemple
                new() { HP =      1, MP =     1, Overkill =      1, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(264, "Fire Rifle", // variant; base row in Bevelle
                new() { HP =      1, MP =     1, Overkill =      1, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   2 }),
            new(338, "Dark Bahamut", // no escape
                new() { HP = 12000000, MP =   999, Overkill =  99999, Str = 255, Def = 234, Mag = 255, MDef = 233, Agi = 255, Luck = 102, Eva =   0, Acc = 255 }),
        ]),

        // === SinBattle ===
        (Areas.SinBattle,
        [
            new(136, "Left Fin", // Airship; no escape; also in: BattleSim
                new() { HP = 195000, MP =   999, Overkill =  10000, Str =  52, Def = 100, Mag =  67, MDef =  50, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new(137, "Right Fin", // Airship; no escape; also in: BattleSim
                new() { HP = 195000, MP =   999, Overkill =  10000, Str =  52, Def = 100, Mag =  67, MDef =  50, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new(138, "Sin", // Sin, with Sinspawn Genais; no escape; also in: BattleSim
                new() { HP = 108000, MP =   999, Overkill =   3000, Str =  16, Def = 100, Mag =  67, MDef = 100, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new(139, "Sinspawn Genais", // Sin; no escape; also in: BattleSim
                new() { HP =  60000, MP =   200, Overkill =   2000, Str =  52, Def =  80, Mag =  78, MDef =  50, Agi =  50, Luck =  15, Eva =   0, Acc =   3 }),
            new(140, "Sin", // Sin; no escape; also in: BattleSim
                new() { HP = 420000, MP =   999, Overkill =  16000, Str =  52, Def =  40, Mag =  69, MDef =  40, Agi =  60, Luck =  15, Eva =   0, Acc =   3 }),
            new(149, "Cid", // in the Evrae and fins fights; no escape; variant; base row in Airship
                new() { HP =   1230, MP =     1, Overkill =      1, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =  32, Luck =   1, Eva =   0, Acc =   3 }),
        ]),

        // === InsideSin ===
        (Areas.InsideSin,
        [
            new( 38, "Ahriman", // variant; base row in MtGagazet
                new() { HP =   8400, MP =   400, Overkill =   4200, Str =  16, Def =   1, Mag =  84, MDef = 180, Agi =  48, Luck =  15, Eva =  18, Acc =   3 }),
            new( 47, "Land Worm", // also in: BattleSim
                new() { HP = 480000, MP =   160, Overkill =  13560, Str =  82, Def =  10, Mag =  70, MDef =  10, Agi =  42, Luck =  15, Eva =   0, Acc =   3 }),
            new( 65, "Great Malboro", // also in: OmegaRuins, BattleSim
                new() { HP = 192000, MP =     1, Overkill =  13560, Str =  62, Def =   1, Mag =  93, MDef =   1, Agi =  36, Luck =  15, Eva =   0, Acc =   3 }),
            new( 86, "Behemoth King", // also in: BattleSim
                new() { HP = 202500, MP =   700, Overkill =  13560, Str =  79, Def =  25, Mag =  88, MDef =  25, Agi =  54, Luck =  15, Eva =   0, Acc =   3 }),
            new( 95, "Demonolith", // also in: OmegaRuins, BattleSim
                new() { HP = 135000, MP =  9999, Overkill =  13560, Str =  57, Def =   1, Mag = 221, MDef =   1, Agi =  36, Luck =  15, Eva =   0, Acc =   3 }),
            new(106, "Mortiphasm", // in the Seymour Omnis fight; no escape; also in: BattleSim
                new() { HP =      1, MP =     1, Overkill =      1, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(116, "Sinscale", // final battle; no escape; variant; base row in CalmLands
                new() { HP =    300, MP =     1, Overkill =    300, Str =  21, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =  84 }),
            new(131, "Seymour Omnis", // no escape; also in: BattleSim
                new() { HP = 480000, MP =   999, Overkill =  15000, Str =  35, Def = 180, Mag =  49, MDef = 100, Agi =  80, Luck =  20, Eva =   0, Acc =   3 }),
            new(132, "Braska's Final Aeon", // no escape; also in: BattleSim
                new() { HP = 180000, MP =   100, Overkill =  20000, Str =  67, Def = 100, Mag =  90, MDef = 100, Agi =  88, Luck =  15, Eva =   0, Acc =  28 }),
            new(163, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =   3000, MP =     1, Overkill =   1000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(164, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =   6000, MP =     1, Overkill =   2000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(165, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =   9000, MP =     1, Overkill =   3000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(166, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =  12000, MP =     1, Overkill =   4000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(167, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =  15000, MP =     1, Overkill =   5000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(168, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =    505, MP =     1, Overkill =    168, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(169, "(no name)", // final battle, with Yu Pagoda; no escape; also in: BattleSim
                new() { HP =    505, MP =     1, Overkill =    169, Str =  18, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   2, Acc =  28 }),
            new(173, "Yu Pagoda", // final battle; no escape; also in: BattleSim
                new() { HP = 196605, MP =  5000, Overkill =   5000, Str =  16, Def =   1, Mag =  44, MDef =  50, Agi =  80, Luck =  15, Eva =   0, Acc =   3 }),
            new(174, "Yu Pagoda", // final battle; no escape; also in: BattleSim
                new() { HP = 196605, MP =  5000, Overkill =   5000, Str =  16, Def =   1, Mag =  44, MDef =  50, Agi =  80, Luck =  15, Eva =   0, Acc =   3 }),
            new(176, "Yu Yevon", // final battle; no escape; also in: BattleSim
                new() { HP = 299995, MP =     1, Overkill =  99999, Str =  16, Def =   1, Mag = 255, MDef =   1, Agi =  88, Luck =   1, Eva =   0, Acc =   3 }),
            new(178, "Cindy", // final battle; no escape; also in: BattleSim
                new() { HP =   6000, MP =     1, Overkill =   2000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   1, Acc =   3 }),
            new(179, "Sandy", // final battle; no escape; also in: BattleSim
                new() { HP =   6000, MP =     1, Overkill =   2000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(180, "Mindy", // final battle; no escape; also in: BattleSim
                new() { HP =   6000, MP =     1, Overkill =   2000, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =   1, Eva =   0, Acc =   3 }),
            new(182, "Gemini", // also in: OmegaRuins, BattleSim
                new() { HP = 108000, MP =     1, Overkill =  13560, Str =  57, Def =  50, Mag =   2, MDef =  30, Agi =  42, Luck =   1, Eva =   1, Acc =  25 }),
            new(184, "Gemini", // also in: OmegaRuins, BattleSim
                new() { HP = 108000, MP =     1, Overkill =  13560, Str =  57, Def =  50, Mag =   2, MDef =  30, Agi =  42, Luck =  15, Eva =   0, Acc =   3 }),
            new(187, "Adamantoise", // also in: OmegaRuins, BattleSim
                new() { HP = 163200, MP =    40, Overkill =  11036, Str =  65, Def =  90, Mag =  69, MDef =  90, Agi =  30, Luck =  15, Eva =   0, Acc =   3 }),
            new(188, "Varuna", // also in: OmegaRuins, BattleSim
                new() { HP = 168000, MP =     1, Overkill =  11036, Str =  25, Def =  70, Mag =  84, MDef =  40, Agi =  52, Luck =  15, Eva =   0, Acc =   3 }),
            new(210, "Barbatos", // also in: BattleSim
                new() { HP = 285000, MP =   480, Overkill =  13560, Str =  71, Def = 100, Mag =  73, MDef =  60, Agi =  56, Luck =  15, Eva =   0, Acc =   3 }),
            new(216, "Exoray", // also in: BattleSim
                new() { HP =  22200, MP =   300, Overkill =  11100, Str =  16, Def =   1, Mag =  53, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc =   3 }),
            new(220, "Wraith", // also in: OmegaRuins, BattleSim
                new() { HP =  66665, MP =  3500, Overkill =  13560, Str =  16, Def = 150, Mag =  53, MDef =  50, Agi =  50, Luck =  15, Eva =   0, Acc =   3 }),
            new(274, "Nishida", // final battle; no escape
                new() { HP =      1, MP =     1, Overkill =      1, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   3 }),
        ]),

        // === OmegaRuins ===
        (Areas.OmegaRuins,
        [
            new( 49, "Defender Z", // variant; base row in ZanarkandDome
                new() { HP = 126900, MP =     1, Overkill =   8848, Str =  77, Def =  70, Mag =  11, MDef =  70, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
            new( 65, "Great Malboro", // variant; base row in InsideSin
                new() { HP = 192000, MP =     1, Overkill =  13560, Str =  62, Def =   1, Mag =  93, MDef =   1, Agi =  36, Luck =  15, Eva =   0, Acc =   3 }),
            new( 83, "Black Element", // also in: BattleSim
                new() { HP =  22800, MP =   500, Overkill =  11400, Str =  16, Def = 250, Mag =  73, MDef =  30, Agi =  40, Luck =  15, Eva =   0, Acc =   3 }),
            new( 90, "Master Coeurl", // also in: BattleSim
                new() { HP =  39000, MP =   540, Overkill =  13560, Str =  72, Def =  50, Mag =  84, MDef =  50, Agi =  56, Luck =  15, Eva =   0, Acc =   3 }),
            new( 95, "Demonolith", // variant; base row in InsideSin
                new() { HP = 135000, MP =  9999, Overkill =  13560, Str =  57, Def =   1, Mag = 221, MDef =   1, Agi =  36, Luck =  15, Eva =   0, Acc =   3 }),
            new( 99, "Ultima Weapon", // also in: BattleSim
                new() { HP = 299995, MP =    99, Overkill =  13560, Str =  86, Def =  60, Mag =  74, MDef =  60, Agi =  64, Luck =  15, Eva =   0, Acc =   3 }),
            new(100, "Omega Weapon", // also in: BattleSim
                new() { HP = 2999995, MP =   999, Overkill =  66666, Str =  93, Def =  90, Mag =  73, MDef =  80, Agi =  76, Luck =  15, Eva =   0, Acc =   3 }),
            new(182, "Gemini", // variant; base row in InsideSin
                new() { HP = 108000, MP =     1, Overkill =  13560, Str =  60, Def =  50, Mag =   2, MDef =  30, Agi =  42, Luck =   1, Eva =   1, Acc =  25 }),
            new(184, "Gemini", // variant; base row in InsideSin
                new() { HP = 108000, MP =     1, Overkill =  13560, Str =  60, Def =  50, Mag =   2, MDef =  30, Agi =  42, Luck =  15, Eva =   0, Acc =   3 }),
            new(187, "Adamantoise", // variant; base row in InsideSin
                new() { HP = 163200, MP =    40, Overkill =  11036, Str =  65, Def =  90, Mag =  69, MDef =  90, Agi =  30, Luck =  15, Eva =   0, Acc =   3 }),
            new(188, "Varuna", // variant; base row in InsideSin
                new() { HP = 168000, MP =     1, Overkill =  11036, Str =  25, Def =  70, Mag =  94, MDef =  40, Agi =  52, Luck =  15, Eva =   0, Acc =   3 }),
            new(211, "???", // variant; base row in Moonflow
                new() { HP =      1, MP =     1, Overkill =  99999, Str =  16, Def =   1, Mag =   2, MDef =   1, Agi =   2, Luck =  15, Eva =   0, Acc =   3 }),
            new(218, "Puroboros", // also in: BattleSim
                new() { HP =  60000, MP =   180, Overkill =  13560, Str =  69, Def =  60, Mag =  71, MDef =  20, Agi =  56, Luck =  15, Eva =   0, Acc =   3 }),
            new(219, "Spirit", // also in: BattleSim
                new() { HP =  30000, MP =   700, Overkill =  13560, Str =  16, Def =  90, Mag =  93, MDef =  30, Agi =  48, Luck =  15, Eva =   0, Acc =   3 }),
            new(220, "Wraith", // variant; base row in InsideSin
                new() { HP =  66665, MP =  3500, Overkill =  13560, Str =  16, Def = 150, Mag =  53, MDef =  50, Agi =  50, Luck =  15, Eva =   0, Acc =   3 }),
            new(224, "Master Tonberry", // also in: BattleSim
                new() { HP = 144000, MP =     1, Overkill =  13560, Str =  83, Def =  40, Mag = 116, MDef =  40, Agi =  42, Luck =  15, Eva =   0, Acc =   3 }),
            new(239, "Zaurus", // also in: BattleSim
                new() { HP =  23550, MP =     1, Overkill =  11775, Str =  65, Def =  50, Mag =   2, MDef = 150, Agi =  92, Luck =  15, Eva =  14, Acc =   3 }),
            new(240, "Halma", // also in: BattleSim
                new() { HP =  39000, MP =     1, Overkill =  13560, Str =  79, Def =  30, Mag =   2, MDef = 150, Agi =  46, Luck =  15, Eva =   0, Acc =   3 }),
            new(242, "Floating Death", // also in: BattleSim
                new() { HP =  20100, MP =   520, Overkill =  10050, Str =  16, Def =  10, Mag = 105, MDef = 150, Agi =  66, Luck =  15, Eva =  18, Acc =   3 }),
            new(244, "Machea", // also in: BattleSim
                new() { HP =  54000, MP =    59, Overkill =  13560, Str =  69, Def =  70, Mag =   2, MDef =  30, Agi =  78, Luck =  15, Eva =   0, Acc =   3 }),
            new(251, "Mimic", // also in: BattleSim
                new() { HP = 180000, MP =    10, Overkill =  13560, Str =  92, Def =   1, Mag =  58, MDef =   1, Agi =  50, Luck =  15, Eva =   0, Acc =   3 }),
            new(252, "Mimic", // also in: BattleSim
                new() { HP = 120000, MP =    10, Overkill =  13560, Str =  57, Def = 150, Mag =  84, MDef = 150, Agi =  58, Luck =  15, Eva =   0, Acc =   3 }),
            new(253, "Mimic", // also in: BattleSim
                new() { HP = 120000, MP =    10, Overkill =  13560, Str =  72, Def = 255, Mag =  26, MDef =   1, Agi =  44, Luck =  15, Eva =   0, Acc =   3 }),
            new(256, "Mimic", // also in: BattleSim
                new() { HP = 120000, MP =    10, Overkill =  13560, Str =  72, Def =   1, Mag = 129, MDef = 255, Agi =  44, Luck =  15, Eva =   0, Acc =   3 }),
        ]),

        // === BattleSim ===
        (Areas.BattleSim,
        [
            new(  1, "Raldo", // variant; base row in MiihenHighroad
                new() { HP =    360, MP =    10, Overkill =    360, Str =  24, Def =   1, Mag =   1, MDef = 120, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(  2, "Bunyip", // variant; base row in MushroomRock
                new() { HP =    600, MP =    15, Overkill =    600, Str =  28, Def =   1, Mag =   1, MDef = 120, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(  3, "Murussu", // variant; base row in MacalaniaForest
                new() { HP =    870, MP =    20, Overkill =    870, Str =  32, Def =   1, Mag =   1, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new(  4, "Mafdet", // variant; base row in MacalaniaLake
                new() { HP =   1065, MP =    25, Overkill =   1065, Str =  37, Def =   1, Mag =   1, MDef = 120, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new(  5, "Shred", // variant; base row in CalmLands
                new() { HP =   2925, MP =    30, Overkill =   2925, Str =  44, Def =   1, Mag =   1, MDef = 180, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new(  6, "Gandarewa", // variant; base row in MushroomRock
                new() { HP =    220, MP =   160, Overkill =    220, Str =  10, Def =   1, Mag =  32, MDef = 120, Agi =  11, Luck =  15, Eva =  12, Acc =   1 }),
            new(  7, "Aerouge", // variant; base row in ThunderPlains
                new() { HP =    300, MP =   220, Overkill =    300, Str =  10, Def =   1, Mag =  22, MDef = 120, Agi =  13, Luck =  15, Eva =  13, Acc =   1 }),
            new(  8, "Imp", // variant; base row in CalmLands
                new() { HP =   1320, MP =   300, Overkill =   1320, Str =  10, Def =   1, Mag =  35, MDef = 180, Agi =  29, Luck =  15, Eva =  16, Acc =   1 }),
            new(  9, "Dingo", // variant; base row in Besaid
                new() { HP =    190, MP =    10, Overkill =    188, Str =  17, Def =   1, Mag =   1, MDef = 120, Agi =  12, Luck =  15, Eva =   5, Acc =   1 }),
            new( 10, "Mi'ihen Fang", // variant; base row in MiihenHighroad
                new() { HP =    240, MP =    20, Overkill =    240, Str =  21, Def =   1, Mag =   1, MDef = 120, Agi =  16, Luck =  15, Eva =   5, Acc =   1 }),
            new( 11, "Garm", // variant; base row in MushroomRock
                new() { HP =    360, MP =    35, Overkill =    360, Str =  22, Def =   1, Mag =   1, MDef = 120, Agi =  19, Luck =  15, Eva =   7, Acc =   1 }),
            new( 12, "Snow Wolf", // variant; base row in MacalaniaLake
                new() { HP =    600, MP =    50, Overkill =    600, Str =  26, Def =   1, Mag =   1, MDef = 120, Agi =  24, Luck =  15, Eva =   8, Acc =   1 }),
            new( 13, "Sand Wolf", // variant; base row in Bikanel
                new() { HP =    675, MP =    55, Overkill =    675, Str =  29, Def =   1, Mag =   1, MDef = 120, Agi =  28, Luck =  15, Eva =   9, Acc =   1 }),
            new( 14, "Skoll", // variant; base row in CalmLands
                new() { HP =   1500, MP =    60, Overkill =   1500, Str =  36, Def =   1, Mag =   1, MDef = 180, Agi =  34, Luck =  15, Eva =  10, Acc =   1 }),
            new( 15, "Bandersnatch", // variant; base row in MtGagazet
                new() { HP =   2700, MP =    75, Overkill =   2700, Str =  41, Def =   1, Mag =   1, MDef = 180, Agi =  38, Luck =  15, Eva =  11, Acc =   1 }),
            new( 16, "Water Flan", // variant; base row in Besaid
                new() { HP =    470, MP =    30, Overkill =    473, Str =  10, Def = 120, Mag =  21, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new( 17, "Thunder Flan", // variant; base row in MiihenHighroad
                new() { HP =    675, MP =    50, Overkill =    675, Str =  10, Def = 120, Mag =  24, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 18, "Snow Flan", // variant; base row in MushroomRock
                new() { HP =    900, MP =   120, Overkill =    900, Str =  10, Def = 120, Mag =  26, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 19, "Ice Flan", // variant; base row in MacalaniaLake
                new() { HP =   2025, MP =   160, Overkill =   2025, Str =  10, Def = 120, Mag =  29, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 20, "Flame Flan", // variant; base row in CalmLands
                new() { HP =   2250, MP =   200, Overkill =   2250, Str =  10, Def = 180, Mag =  28, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 21, "Dark Flan", // variant; base row in MtGagazet
                new() { HP =  19200, MP =   250, Overkill =  19200, Str =  10, Def = 220, Mag =  42, MDef = 200, Agi =  13, Luck =  15, Eva =   0, Acc =   1 }),
            new( 22, "Dinonix", // variant; base row in Kilika
                new() { HP =    210, MP =    25, Overkill =    210, Str =  19, Def =   1, Mag =   1, MDef = 120, Agi =  16, Luck =  15, Eva =   5, Acc =   1 }),
            new( 23, "Ipiria", // variant; base row in MiihenHighroad
                new() { HP =    270, MP =    35, Overkill =    270, Str =  20, Def =   1, Mag =   1, MDef = 120, Agi =  16, Luck =  15, Eva =   7, Acc =   1 }),
            new( 24, "Raptor", // variant; base row in MushroomRock
                new() { HP =    300, MP =    45, Overkill =    300, Str =  23, Def =   1, Mag =   1, MDef = 120, Agi =  17, Luck =  15, Eva =   7, Acc =   1 }),
            new( 25, "Melusine", // variant; base row in ThunderPlains
                new() { HP =    400, MP =    65, Overkill =    405, Str =  26, Def =   1, Mag =   1, MDef = 120, Agi =  20, Luck =  15, Eva =   8, Acc =   1 }),
            new( 26, "Iguion", // variant; base row in MacalaniaForest
                new() { HP =    555, MP =    70, Overkill =    555, Str =  29, Def =   1, Mag =   1, MDef = 120, Agi =  23, Luck =  15, Eva =   8, Acc =   1 }),
            new( 27, "Yowie", // variant; base row in CalmLands
                new() { HP =   1350, MP =    95, Overkill =   1350, Str =  33, Def =   1, Mag =   1, MDef = 180, Agi =  35, Luck =  15, Eva =  10, Acc =   1 }),
            new( 28, "Condor", // variant; base row in Besaid
                new() { HP =    140, MP =    15, Overkill =    143, Str =  13, Def =   1, Mag =   1, MDef =   1, Agi =  13, Luck =  15, Eva =  10, Acc =   1 }),
            new( 29, "Simurgh", // variant; base row in MushroomRock
                new() { HP =    300, MP =    27, Overkill =    300, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new( 30, "Alcyone", // variant; base row in Bikanel
                new() { HP =    645, MP =    42, Overkill =    645, Str =  21, Def =   1, Mag =   1, MDef =   1, Agi =  31, Luck =  15, Eva =  15, Acc =   1 }),
            new( 31, "Killer Bee", // variant; base row in Kilika
                new() { HP =    165, MP =     5, Overkill =    165, Str =  13, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =  15, Eva =  10, Acc =   1 }),
            new( 32, "Bite Bug", // variant; base row in MushroomRock
                new() { HP =    300, MP =    10, Overkill =    300, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =  18, Luck =  15, Eva =  12, Acc =   1 }),
            new( 33, "Wasp", // variant; base row in MacalaniaForest
                new() { HP =    540, MP =    30, Overkill =    540, Str =  22, Def =   1, Mag =   1, MDef =   1, Agi =  22, Luck =  15, Eva =  13, Acc =   1 }),
            new( 34, "Nebiros", // variant; base row in CalmLands
                new() { HP =   1050, MP =    65, Overkill =   1050, Str =  28, Def =   1, Mag =   1, MDef =   1, Agi =  26, Luck =  15, Eva =  16, Acc =   1 }),
            new( 35, "Floating Eye", // variant; base row in MiihenHighroad
                new() { HP =    210, MP =   200, Overkill =    210, Str =  10, Def =   1, Mag =  25, MDef = 120, Agi =  12, Luck =  15, Eva =  11, Acc =   1 }),
            new( 36, "Buer", // variant; base row in ThunderPlains
                new() { HP =    345, MP =   250, Overkill =    345, Str =  10, Def =   1, Mag =  31, MDef = 120, Agi =  14, Luck =  15, Eva =  12, Acc =   1 }),
            new( 37, "Evil Eye", // variant; base row in MacalaniaLake
                new() { HP =    465, MP =   300, Overkill =    465, Str =  10, Def =   1, Mag =  36, MDef = 120, Agi =  18, Luck =  15, Eva =  13, Acc =   1 }),
            new( 38, "Ahriman", // variant; base row in MtGagazet
                new() { HP =   4200, MP =   400, Overkill =   4200, Str =  10, Def =   1, Mag =  53, MDef = 180, Agi =  29, Luck =  15, Eva =  18, Acc =   1 }),
            new( 39, "Ragora", // variant; base row in Kilika
                new() { HP =   1170, MP =    15, Overkill =   1170, Str =  23, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new( 40, "Grat", // variant; base row in MtGagazet
                new() { HP =   6000, MP =    25, Overkill =   6000, Str =  36, Def =  50, Mag =   1, MDef =  50, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 41, "Sahagin",
                new() { HP =    300, MP =    10, Overkill =    300, Str =  13, Def =   1, Mag =   1, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 42, "Sahagin", // variant; base row in Bevelle
                new() { HP =    570, MP =    20, Overkill =    570, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =  22, Luck =  15, Eva =   0, Acc =   1 }),
            new( 43, "Sahagin", // variant; base row in BevelleTemple
                new() { HP =   2070, MP =    20, Overkill =   2070, Str =  36, Def =  15, Mag =  33, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =   1 }),
            new( 44, "Garuda", // variant; base row in Besaid
                new() { HP =   6000, MP =    50, Overkill =    560, Str =  27, Def =   1, Mag =  56, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 45, "Zu", // variant; base row in Bikanel
                new() { HP =  27000, MP =    50, Overkill =   1432, Str =  47, Def =  20, Mag =  49, MDef =  20, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new( 46, "Sand Worm", // variant; base row in Bikanel
                new() { HP =  67500, MP =   100, Overkill =   1432, Str =  38, Def =   5, Mag =  39, MDef =   5, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new( 47, "Land Worm", // variant; base row in InsideSin
                new() { HP = 120000, MP =   160, Overkill =  13560, Str =  69, Def =  10, Mag =  70, MDef =  10, Agi =  25, Luck =  15, Eva =   0, Acc =   1 }),
            new( 48, "Defender", // variant; base row in CalmLands
                new() { HP =  18000, MP =     1, Overkill =   4060, Str =  51, Def =   1, Mag =   7, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =   1 }),
            new( 49, "Defender Z", // variant; base row in ZanarkandDome
                new() { HP =  63450, MP =     1, Overkill =   8848, Str =  57, Def =  70, Mag =   7, MDef =  70, Agi =  19, Luck =  15, Eva =   0, Acc =   1 }),
            new( 50, "Ghost", // variant; base row in CalmLands
                new() { HP =  15000, MP =   350, Overkill =   4060, Str =  10, Def = 120, Mag =  46, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 51, "Phlegyas", // variant; base row in Besaid
                new() { HP =   2520, MP =    50, Overkill =   2108, Str =  33, Def =   1, Mag =  46, MDef =  20, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 52, "Achelous", // variant; base row in MtGagazet
                new() { HP =   7650, MP =    85, Overkill =   7500, Str =  42, Def =  10, Mag =  73, MDef =  20, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new( 53, "Remora", // variant; base row in Bevelle
                new() { HP =   4500, MP =    22, Overkill =   2108, Str =  38, Def =  30, Mag =  35, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =   1 }),
            new( 54, "Maelspike", // variant; base row in MtGagazet
                new() { HP =  15000, MP =    35, Overkill =   7500, Str =  51, Def =  50, Mag =  46, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 55, "Dual Horn", // variant; base row in MiihenHighroad
                new() { HP =   2810, MP =    18, Overkill =    560, Str =  28, Def =   1, Mag =   4, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 56, "Valaha", // variant; base row in CalmLands
                new() { HP =  13050, MP =    29, Overkill =   4060, Str =  46, Def =   1, Mag =  29, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc =   1 }),
            new( 57, "Grendel", // variant; base row in MtGagazet
                new() { HP =  14250, MP =    62, Overkill =   6972, Str =  52, Def =  50, Mag =  32, MDef =   1, Agi =  37, Luck =  15, Eva =   0, Acc =   1 }),
            new( 58, "Octopus", // variant; base row in Bevelle
                new() { HP =   6750, MP =     1, Overkill =   2108, Str =  34, Def =   1, Mag =   7, MDef =   1, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new( 59, "Vouivre", // variant; base row in MiihenHighroad
                new() { HP =    380, MP =    22, Overkill =    383, Str =  26, Def =   1, Mag =  29, MDef = 120, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 60, "Lamashtu", // variant; base row in MushroomRock
                new() { HP =    410, MP =    21, Overkill =    413, Str =  29, Def =   1, Mag =  28, MDef = 120, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 61, "Kusariqqu", // variant; base row in ThunderPlains
                new() { HP =    670, MP =    31, Overkill =    668, Str =  41, Def =   1, Mag =  49, MDef = 120, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 62, "Mushussu", // variant; base row in Bikanel
                new() { HP =   1020, MP =    38, Overkill =   1020, Str =  46, Def =   1, Mag =  59, MDef = 120, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 63, "Nidhogg", // variant; base row in CalmLands
                new() { HP =   3000, MP =    46, Overkill =   3000, Str =  54, Def =   1, Mag =  70, MDef = 180, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new( 64, "Malboro", // variant; base row in CalmLands
                new() { HP =  40500, MP =     1, Overkill =   4060, Str =  41, Def =   1, Mag =  45, MDef =   1, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new( 65, "Great Malboro", // variant; base row in InsideSin
                new() { HP =  96000, MP =     1, Overkill =  13560, Str =  46, Def =   1, Mag =  59, MDef =   1, Agi =  22, Luck =  15, Eva =   0, Acc =   1 }),
            new( 66, "Ogre", // variant; base row in CalmLands
                new() { HP =  14100, MP =     3, Overkill =   4060, Str =  36, Def =   1, Mag =   1, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new( 67, "Bashura", // variant; base row in MtGagazet
                new() { HP =  25500, MP =     5, Overkill =   6972, Str =  43, Def =  45, Mag =   1, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   1 }),
            new( 68, "Piranha", // variant; base row in CidShip
                new() { HP =     75, MP =     1, Overkill =    225, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new( 69, "Piranha", // variant; base row in CidShip
                new() { HP =    150, MP =     2, Overkill =    225, Str =  13, Def =   1, Mag =   1, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 70, "Piranha", // variant; base row in CidShip
                new() { HP =    225, MP =     3, Overkill =    225, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 71, "Splasher", // variant; base row in MtGagazet
                new() { HP =    300, MP =     2, Overkill =    900, Str =  19, Def =   1, Mag =   1, MDef =   1, Agi =  24, Luck =  15, Eva =  10, Acc =   1 }),
            new( 72, "Splasher", // variant; base row in MtGagazet
                new() { HP =    600, MP =     4, Overkill =    900, Str =  24, Def =   1, Mag =   1, MDef =   1, Agi =  20, Luck =  15, Eva =   8, Acc =   1 }),
            new( 73, "Splasher", // variant; base row in MtGagazet
                new() { HP =    900, MP =     6, Overkill =    900, Str =  31, Def =   1, Mag =   1, MDef =   1, Agi =  18, Luck =  15, Eva =   6, Acc =   1 }),
            new( 74, "Vepar",
                new() { HP =    900, MP =     2, Overkill =   2700, Str =  26, Def =   1, Mag =   1, MDef =   1, Agi =  42, Luck =  15, Eva =  12, Acc =   1 }),
            new( 75, "Vepar",
                new() { HP =   1800, MP =     4, Overkill =   2700, Str =  36, Def =   1, Mag =   1, MDef =   1, Agi =  38, Luck =  15, Eva =  10, Acc =   1 }),
            new( 76, "Vepar",
                new() { HP =   2700, MP =     6, Overkill =   2700, Str =  43, Def =   1, Mag =   1, MDef =   1, Agi =  35, Luck =  15, Eva =   8, Acc =   1 }),
            new( 77, "Yellow Element", // variant; base row in Kilika
                new() { HP =    450, MP =   100, Overkill =    450, Str =  10, Def = 120, Mag =  25, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new( 78, "White Element", // variant; base row in MiihenHighroad
                new() { HP =    585, MP =   120, Overkill =    585, Str =  10, Def = 120, Mag =  31, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new( 79, "Red Element", // variant; base row in MushroomRock
                new() { HP =    675, MP =   130, Overkill =    675, Str =  10, Def = 120, Mag =  32, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 80, "Gold Element", // variant; base row in ThunderPlains
                new() { HP =   1800, MP =   180, Overkill =   1800, Str =  10, Def = 120, Mag =  45, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 81, "Blue Element", // variant; base row in MacalaniaForest
                new() { HP =   2250, MP =   220, Overkill =   2250, Str =  10, Def = 120, Mag =  38, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 82, "Dark Element", // variant; base row in CalmLands
                new() { HP =   2700, MP =   280, Overkill =   2700, Str =  10, Def = 190, Mag =  42, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =   1 }),
            new( 83, "Black Element", // variant; base row in OmegaRuins
                new() { HP =  11400, MP =   500, Overkill =  11400, Str =  10, Def = 250, Mag =  46, MDef =  30, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new( 84, "Epaaj", // variant; base row in CalmLands
                new() { HP =  13050, MP =    25, Overkill =   4060, Str =  36, Def =  20, Mag =   1, MDef =  20, Agi =  34, Luck =  15, Eva =   0, Acc =   1 }),
            new( 85, "Behemoth", // variant; base row in MtGagazet
                new() { HP =  34500, MP =   480, Overkill =   6972, Str =  54, Def =   1, Mag =  52, MDef =   1, Agi =  28, Luck =  15, Eva =   0, Acc =   1 }),
            new( 86, "Behemoth King", // variant; base row in InsideSin
                new() { HP = 101250, MP =   700, Overkill =  13560, Str =  58, Def =  25, Mag =  62, MDef =  25, Agi =  32, Luck =  15, Eva =   0, Acc =   1 }),
            new( 87, "Chimera", // variant; base row in MacalaniaForest
                new() { HP =   7875, MP =   130, Overkill =   1432, Str =  32, Def =   1, Mag =  31, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new( 88, "Chimera Brain", // variant; base row in CalmLands
                new() { HP =  14700, MP =   250, Overkill =   4060, Str =  43, Def =  10, Mag =  45, MDef =  10, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 89, "Coeurl", // variant; base row in CalmLands
                new() { HP =   9000, MP =   480, Overkill =   4060, Str =  48, Def =   1, Mag =  36, MDef =  40, Agi =  22, Luck =  15, Eva =   0, Acc =   1 }),
            new( 90, "Master Coeurl", // variant; base row in OmegaRuins
                new() { HP =  19500, MP =   540, Overkill =  13560, Str =  53, Def =  50, Mag =  53, MDef =  50, Agi =  34, Luck =  15, Eva =   0, Acc =   1 }),
            new( 91, "Mech Guard", // variant; base row in Bikanel
                new() { HP =   1920, MP =     1, Overkill =   1432, Str =  32, Def =   1, Mag =   1, MDef =   1, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new( 92, "Mech Scouter", // variant; base row in CalmLands
                new() { HP =   4125, MP =     1, Overkill =   4125, Str =  38, Def =   1, Mag =   1, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 93, "Mech Scouter", // variant; base row in CalmLands
                new() { HP =   4125, MP =     1, Overkill =   4125, Str =  38, Def =   1, Mag =   1, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new( 94, "Mech Leader", // variant; base row in MtGagazet
                new() { HP =   5550, MP =     1, Overkill =   5550, Str =  39, Def =   5, Mag =  39, MDef =   5, Agi =  23, Luck =  15, Eva =   0, Acc =   1 }),
            new( 95, "Demonolith", // variant; base row in InsideSin
                new() { HP =  67500, MP =  9999, Overkill =  13560, Str =  42, Def =   1, Mag = 140, MDef =   1, Agi =  22, Luck =  15, Eva =   0, Acc =   1 }),
            new( 96, "Mech Gunner", // variant; base row in Bikanel
                new() { HP =   4200, MP =     1, Overkill =   1432, Str =  39, Def =  10, Mag =   1, MDef =  10, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new( 97, "Mech Hunter", // variant; base row in CalmLands
                new() { HP =   8250, MP =     1, Overkill =   4060, Str =  46, Def =  10, Mag =   1, MDef =  10, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new( 98, "Mech Defender", // variant; base row in MtGagazet
                new() { HP =  13050, MP =     1, Overkill =   5384, Str =  51, Def =  15, Mag =   1, MDef =  10, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new( 99, "Ultima Weapon", // variant; base row in OmegaRuins
                new() { HP = 150000, MP =    99, Overkill =  13560, Str =  63, Def =  60, Mag =  63, MDef =  60, Agi =  38, Luck =  15, Eva =   0, Acc =   1 }),
            new(100, "Omega Weapon", // variant; base row in OmegaRuins
                new() { HP = 1500000, MP =   999, Overkill =  66666, Str =  81, Def =  90, Mag =  80, MDef =  80, Agi =  46, Luck =  15, Eva =   0, Acc =   1 }),
            new(101, "Tros", // variant; base row in CidShip
                new() { HP =   3300, MP =    10, Overkill =    600, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =  24 },
                elements: new() { Half = ElementFlags.NONE } /* the game's: the base row's change is for its zone only */),
            new(102, "Sinspawn Geneaux", // variant; base row in Kilika
                new() { HP =   4500, MP =    30, Overkill =    900, Str =  20, Def =   1, Mag =  14, MDef =   1, Agi =   8, Luck =   1, Eva =   0, Acc = 120 }),
            new(103, "Geneaux's Tentacle", // variant; base row in Kilika
                new() { HP =    675, MP =    10, Overkill =    500, Str =  19, Def =   1, Mag =   1, MDef =   1, Agi =  12, Luck =  10, Eva =   0, Acc =  24 }),
            new(104, "Chocobo Eater", // variant; base row in MiihenHighroad
                new() { HP =  15000, MP =     5, Overkill =    800, Str =  32, Def =  25, Mag =  28, MDef =  35, Agi =  14, Luck =  15, Eva =   0, Acc =  30 }),
            new(105, "Neslug", // Monster Arena creation
                new() { HP = 6000000, MP =   999, Overkill =  12000, Str = 164, Def =  80, Mag = 183, MDef =  80, Agi =  52, Luck =  20, Eva =   0, Acc =   1 }),
            new(106, "Mortiphasm", // variant; base row in InsideSin
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(107, "Sinscale", // variant; base row in ShipLiki
                new() { HP =    300, MP =     0, Overkill =    400, Str =  17, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =   1, Eva =   0, Acc =   1 }),
            new(108, "Sinscale",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(109, "Geosgaeno", // variant; base row in BaajTemple
                new() { HP =  49150, MP =   128, Overkill =  32767, Str =  46, Def =  50, Mag =  56, MDef =  50, Agi =  58, Luck =  15, Eva =   0, Acc =  60 }),
            new(110, "Oblitzerator", // variant; base row in CidShip
                new() { HP =   9000, MP =    10, Overkill =    600, Str =  21, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =  12 }),
            new(111, "Extractor", // variant; base row in Moonflow
                new() { HP =   6000, MP =    10, Overkill =    600, Str =  29, Def =   1, Mag =  21, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =  36 }),
            new(112, "Kimahri", // variant; base row in Besaid
                new() { HP =   1125, MP =    10, Overkill =    300, Str =  14, Def =  15, Mag =  11, MDef =   5, Agi =  18, Luck =  15, Eva =   0, Acc =  12 }),
            new(113, "Sin", // variant; base row in ShipLiki
                new() { HP =   3000, MP =   100, Overkill =   1000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(114, "Sinspawn Echuilles", // variant; base row in ShipLiki
                new() { HP =   3000, MP =    20, Overkill =    400, Str =  14, Def =   1, Mag =  21, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =  18 }),
            new(115, "Sinscale", // variant; base row in ShipLiki
                new() { HP =    150, MP =     0, Overkill =    300, Str =  15, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc = 120 }),
            new(116, "Sinscale", // variant; base row in CalmLands
                new() { HP =    150, MP =     1, Overkill =    300, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =  36 }),
            new(117, "Sinspawn Gui", // variant; base row in MushroomRock
                new() { HP =  18000, MP =    30, Overkill =    800, Str =  37, Def =   1, Mag =  28, MDef =  30, Agi =  12, Luck =  15, Eva =   0, Acc = 120 }),
            new(118, "Mortiphasm",
                new() { HP =   9000, MP =    30, Overkill =   1000, Str =  26, Def =   1, Mag =  28, MDef =   1, Agi =  12, Luck =  20, Eva =   0, Acc =  36 }),
            new(119, "Evrae", // variant; base row in Airship
                new() { HP =  48000, MP =   500, Overkill =   2000, Str =  46, Def =   1, Mag =  42, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc = 120 }),
            new(120, "Evrae Altana", // variant; base row in Bevelle
                new() { HP =  24575, MP =   200, Overkill =   2000, Str =  41, Def =   1, Mag =  38, MDef =   1, Agi =  30, Luck =  15, Eva =   0, Acc = 120 }),
            new(121, "Spherimorph", // variant; base row in MacalaniaForest
                new() { HP =  18000, MP =   100, Overkill =   2000, Str =  26, Def = 100, Mag =  28, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =  36 }),
            new(122, "Crawler", // variant; base row in MacalaniaLake
                new() { HP =  24000, MP =     1, Overkill =   4000, Str =  32, Def = 100, Mag =  42, MDef =  50, Agi =  24, Luck =  15, Eva =   0, Acc =  36 }),
            new(123, "Negator", // variant; base row in MacalaniaLake
                new() { HP =   1500, MP =     1, Overkill =   1000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(124, "Seymour", // variant; base row in MacalaniaTemple
                new() { HP =   9000, MP =   100, Overkill =   1400, Str =  26, Def =   1, Mag =  35, MDef =  25, Agi =  24, Luck =  15, Eva =   0, Acc = 120 }),
            new(125, "Anima", // variant; base row in MacalaniaTemple
                new() { HP =  27000, MP =    50, Overkill =   1400, Str =  32, Def =   1, Mag =  28, MDef =   1, Agi =  30, Luck =  20, Eva =   0, Acc =  36 }),
            new(126, "Seymour Natus", // variant; base row in Bevelle
                new() { HP =  54000, MP =   200, Overkill =   3500, Str =  38, Def =   1, Mag =  35, MDef =   1, Agi =  25, Luck =  15, Eva =   0, Acc = 120 }),
            new(127, "Mortibody", // variant; base row in Bevelle
                new() { HP =   6000, MP =    50, Overkill =  36000, Str =  28, Def =  50, Mag =  28, MDef =   1, Agi =  34, Luck =  20, Eva =   0, Acc = 120 }),
            new(128, "Sanctuary Keeper", // variant; base row in MtGagazet
                new() { HP =  60000, MP =   256, Overkill =   6400, Str =  47, Def = 100, Mag =  56, MDef = 100, Agi =  38, Luck =  15, Eva =   0, Acc =  60 }),
            new(129, "Spectral Keeper", // variant; base row in ZanarkandDome
                new() { HP =  78000, MP =   500, Overkill =   8000, Str =  46, Def = 100, Mag =   1, MDef = 100, Agi =  43, Luck =  15, Eva =   0, Acc =  10 }),
            new(130, "Yunalesca", // variant; base row in ZanarkandDome
                new() { HP = 198000, MP =   500, Overkill =  10000, Str =  26, Def =  50, Mag =  42, MDef =  50, Agi =  48, Luck =  20, Eva =   0, Acc =   1 }),
            new(131, "Seymour Omnis", // variant; base row in InsideSin
                new() { HP = 120000, MP =   999, Overkill =  15000, Str =  26, Def = 180, Mag =  49, MDef = 100, Agi =  48, Luck =  20, Eva =   0, Acc =   1 }),
            new(132, "Braska's Final Aeon", // variant; base row in InsideSin
                new() { HP =  90000, MP =   100, Overkill =  20000, Str =  57, Def = 100, Mag =  70, MDef = 100, Agi =  53, Luck =  15, Eva =   0, Acc =  12 }),
            new(133, "Crane", // variant; base row in CidShip
                new() { HP =  98300, MP =     0, Overkill =  65535, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva = 100, Acc =  24 }),
            new(134, "Biran Ronso", // variant; base row in MtGagazet
                new() { HP =  15000, MP =   200, Overkill =   2500, Str =  32, Def =  30, Mag =  42, MDef =  10, Agi =  38, Luck =  15, Eva =   0, Acc = 120 }),
            new(135, "Yenke Ronso", // variant; base row in MtGagazet
                new() { HP =  15000, MP =   200, Overkill =   2500, Str =  32, Def =  30, Mag =  42, MDef =  10, Agi =  38, Luck =  15, Eva =   0, Acc = 120 }),
            new(136, "Left Fin", // variant; base row in SinBattle
                new() { HP =  97500, MP =   999, Overkill =  10000, Str =  38, Def = 100, Mag =  42, MDef =  50, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(137, "Right Fin", // variant; base row in SinBattle
                new() { HP =  97500, MP =   999, Overkill =  10000, Str =  38, Def = 100, Mag =  42, MDef =  50, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(138, "Sin", // variant; base row in SinBattle
                new() { HP =  54000, MP =   999, Overkill =   3000, Str =  10, Def = 100, Mag =  42, MDef = 100, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(139, "Sinspawn Genais", // variant; base row in SinBattle
                new() { HP =  30000, MP =   200, Overkill =   2000, Str =  38, Def =  80, Mag =  49, MDef =  50, Agi =  30, Luck =  15, Eva =   0, Acc =   1 }),
            new(140, "Sin", // variant; base row in SinBattle
                new() { HP = 210000, MP =   999, Overkill =  16000, Str =  38, Def =  40, Mag =  42, MDef =  40, Agi =  36, Luck =  15, Eva =   0, Acc =   1 }),
            new(141, "Guado Guardian", // variant; base row in MacalaniaTemple
                new() { HP =   3000, MP =    10, Overkill =   2000, Str =  14, Def =   1, Mag =  21, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc = 120 }),
            new(142, "Seymour Flux", // variant; base row in MtGagazet
                new() { HP = 105000, MP =   512, Overkill =   3500, Str =  38, Def =  40, Mag =  21, MDef =  40, Agi =  46, Luck =  15, Eva =   0, Acc = 120 }),
            new(143, "Mortiorchis", // variant; base row in MtGagazet
                new() { HP =   6000, MP =   512, Overkill =  36000, Str =  51, Def = 100, Mag =  56, MDef =   1, Agi =  46, Luck =  15, Eva =   0, Acc = 120 }),
            new(144, "Kimahri Weapon", // variant; base row in Besaid
                new() { HP =   6975, MP =     1, Overkill =   4649, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(145, "Sinscale",
                new() { HP =     75, MP =     0, Overkill =    500, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =   1 }),
            new(146, "Circle", // variant; base row in ZanarkandDome
                new() { HP =  15000, MP =     1, Overkill =  10000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(147, "Sinscale", // variant; base row in DreamZanarkand
                new() { HP =    150, MP =     0, Overkill =    500, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =   1 }),
            new(148, "Sinscale", // variant; base row in DreamZanarkand
                new() { HP =    150, MP =     0, Overkill =    500, Str =  11, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =   1 }),
            new(149, "Cid", // variant; base row in Airship
                new() { HP =    615, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =  19, Luck =   1, Eva =   0, Acc =   1 }),
            new(150, "Mortiphasm",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(151, "Vouivre", // variant; base row in Luca
                new() { HP =    380, MP =     1, Overkill =    500, Str =  26, Def =   1, Mag =   1, MDef =   1, Agi =   4, Luck =   1, Eva =   0, Acc =  30 }),
            new(152, "Worker", // variant; base row in Luca
                new() { HP =    450, MP =     1, Overkill =    600, Str =  16, Def = 100, Mag =   1, MDef =   1, Agi =  12, Luck =  15, Eva =   0, Acc =  18 }),
            new(153, "Lord Ochu", // variant; base row in Kilika
                new() { HP =   6975, MP =    39, Overkill =    800, Str =  20, Def =   1, Mag =  32, MDef =   1, Agi =  10, Luck =  20, Eva =   0, Acc =  12 },
                loot: new() // the game's: the base row's change is for its zone only
                {
                    Drop1     = new(0x2056, 1), Drop1Rare     = new(0x2055, 1),
                    Drop2     = new(0x0000, 0), Drop2Rare     = new(0x0000, 0),
                    Overkill1 = new(0x2056, 2), Overkill1Rare = new(0x2055, 2),
                    Overkill2 = new(0x0000, 0), Overkill2Rare = new(0x0000, 0),
                }),
            new(154, "Mortiphasm",
                new() { HP =   9000, MP =     1, Overkill =   6000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =  36 }),
            new(155, "Sahagin", // variant; base row in BaajTemple
                new() { HP =    150, MP =     5, Overkill =    200, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   6, Luck =   1, Eva =   0, Acc =  30 }),
            new(156, "Sahagin Chief", // variant; base row in Luca
                new() { HP =    255, MP =     5, Overkill =    340, Str =  16, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =   1, Eva =   0, Acc =  30 }),
            new(157, "Garuda", // variant; base row in Luca
                new() { HP =   2700, MP =    10, Overkill =    500, Str =  23, Def =   1, Mag =  16, MDef =   1, Agi =  12, Luck =  15, Eva =   0, Acc =  24 }),
            new(158, "Klikk", // variant; base row in BaajTemple
                new() { HP =   2250, MP =     5, Overkill =    400, Str =  19, Def =   1, Mag =   1, MDef =   1, Agi =   5, Luck =  15, Eva =   0, Acc =  60 }),
            new(159, "Sinspawn Ammes", // variant; base row in DreamZanarkand
                new() { HP =   3600, MP =   400, Overkill =   1000, Str =  10, Def =   1, Mag =   7, MDef =   1, Agi =  11, Luck =  10, Eva =   0, Acc =   1 }),
            new(160, "Head", // variant; base row in MushroomRock
                new() { HP =   6000, MP =   200, Overkill =    800, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =  18, Luck =   1, Eva =   0, Acc =   1 }),
            new(161, "Arm", // variant; base row in MushroomRock
                new() { HP =   1200, MP =     1, Overkill =    500, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(162, "Gate Lock", // variant; base row in Bevelle
                new() { HP =    750, MP =     1, Overkill =   2000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(163, "(no name)", // variant; base row in InsideSin
                new() { HP =   1500, MP =     1, Overkill =   1000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(164, "(no name)", // variant; base row in InsideSin
                new() { HP =   3000, MP =     1, Overkill =   2000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(165, "(no name)", // variant; base row in InsideSin
                new() { HP =   4500, MP =     1, Overkill =   3000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(166, "(no name)", // variant; base row in InsideSin
                new() { HP =   6000, MP =     1, Overkill =   4000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(167, "(no name)", // variant; base row in InsideSin
                new() { HP =   7500, MP =     1, Overkill =   5000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(168, "(no name)", // variant; base row in InsideSin
                new() { HP =    250, MP =     1, Overkill =    168, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(169, "(no name)", // variant; base row in InsideSin
                new() { HP =    255, MP =     1, Overkill =    169, Str =  12, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   2, Acc =  12 }),
            new(170, "Tanker", // variant; base row in DreamZanarkand
                new() { HP =   1500, MP =     1, Overkill =   1000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(171, "Gate Lock", // variant; base row in Bevelle
                new() { HP =    750, MP =     1, Overkill =   2000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(172, "Monster 172",
                new() { HP =    260, MP =     1, Overkill =    172, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(173, "Yu Pagoda", // variant; base row in InsideSin
                new() { HP =  98300, MP =  5000, Overkill =   5000, Str =  10, Def =   1, Mag =  28, MDef =  50, Agi =  48, Luck =  15, Eva =   0, Acc =   1 }),
            new(174, "Yu Pagoda", // variant; base row in InsideSin
                new() { HP =  98300, MP =  5000, Overkill =   5000, Str =  10, Def =   1, Mag =  28, MDef =  50, Agi =  48, Luck =  15, Eva =   0, Acc =   1 }),
            new(175, "Tentacle",
                new() { HP =  98300, MP =     1, Overkill =  65535, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(176, "Yu Yevon", // variant; base row in InsideSin
                new() { HP = 150000, MP =     1, Overkill =  99999, Str =  10, Def =   1, Mag = 255, MDef =   1, Agi =  53, Luck =   1, Eva =   0, Acc =   1 }),
            new(177, "Mortiphasm",
                new() { HP =   8945, MP =     1, Overkill =   5963, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(178, "Cindy", // variant; base row in InsideSin
                new() { HP =   3000, MP =     1, Overkill =   2000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   1, Acc =   1 }),
            new(179, "Sandy", // variant; base row in InsideSin
                new() { HP =   3000, MP =     1, Overkill =   2000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(180, "Mindy", // variant; base row in InsideSin
                new() { HP =   3000, MP =     1, Overkill =   2000, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(181, "Iron Giant", // variant; base row in ThunderPlains
                new() { HP =   5400, MP =     1, Overkill =    924, Str =  38, Def =   1, Mag =   1, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new(182, "Gemini", // variant; base row in InsideSin
                new() { HP =  54000, MP =     1, Overkill =  13560, Str =  42, Def =  50, Mag =   1, MDef =  30, Agi =  25, Luck =   1, Eva =   1, Acc =  11 }),
            new(183, "Gemini",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(184, "Gemini", // variant; base row in InsideSin
                new() { HP =  54000, MP =     1, Overkill =  13560, Str =  42, Def =  50, Mag =   1, MDef =  30, Agi =  25, Luck =  15, Eva =   0, Acc =   1 }),
            new(185, "Basilisk", // variant; base row in MushroomRock
                new() { HP =   3040, MP =    20, Overkill =    924, Str =  19, Def =   1, Mag =  49, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new(186, "Anacondaur", // variant; base row in CalmLands
                new() { HP =   8700, MP =    70, Overkill =   4060, Str =  34, Def =   1, Mag =  67, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   1 }),
            new(187, "Adamantoise", // variant; base row in InsideSin
                new() { HP =  81600, MP =    40, Overkill =  11036, Str =  48, Def =  90, Mag =  43, MDef =  90, Agi =  18, Luck =  15, Eva =   0, Acc =   1 }),
            new(188, "Varuna", // variant; base row in InsideSin
                new() { HP =  84000, MP =     1, Overkill =  11036, Str =  17, Def =  70, Mag =  53, MDef =  40, Agi =  31, Luck =  15, Eva =   0, Acc =   1 }),
            new(189, "Ochu", // variant; base row in MushroomRock
                new() { HP =  10800, MP =    35, Overkill =    924, Str =  28, Def =   1, Mag =  19, MDef =   1, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(190, "Mandragora", // variant; base row in MtGagazet
                new() { HP =  46500, MP =   120, Overkill =   5384, Str =  43, Def =  12, Mag =  56, MDef =  15, Agi =  16, Luck =  15, Eva =   0, Acc =   1 }),
            new(191, "YAT-99", // variant; base row in Bevelle
                new() { HP =   4050, MP =     1, Overkill =   2108, Str =  51, Def =   1, Mag =  45, MDef = 120, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new(192, "YAT-97", // variant; base row in ZanarkandDome
                new() { HP =   5550, MP =     1, Overkill =   5550, Str =  54, Def =   1, Mag =  53, MDef = 120, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new(193, "Bomb", // variant; base row in MiihenHighroad
                new() { HP =   1275, MP =    30, Overkill =    560, Str =  24, Def =   1, Mag =  28, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =   1 }),
            new(194, "Grenade", // variant; base row in MtGagazet
                new() { HP =  11250, MP =    63, Overkill =   5384, Str =  33, Def =   1, Mag =  33, MDef = 150, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new(195, "YKT-63", // variant; base row in Bevelle
                new() { HP =   6300, MP =     1, Overkill =   2108, Str =  38, Def =   1, Mag =   1, MDef =  60, Agi =  26, Luck =  15, Eva =   0, Acc =   1 }),
            new(196, "YKT-11", // variant; base row in ZanarkandDome
                new() { HP =   9300, MP =     1, Overkill =   8848, Str =  43, Def =   1, Mag =   1, MDef =  60, Agi =  30, Luck =  15, Eva =   0, Acc =   1 }),
            new(197, "Warrior Monk", // variant; base row in BevelleTemple
                new() { HP =   2100, MP =    20, Overkill =   2100, Str =  26, Def =   1, Mag =  28, MDef =   1, Agi =  23, Luck =  15, Eva =   0, Acc =   1 }),
            new(198, "Fallen Monk", // variant; base row in ZanarkandDome
                new() { HP =   4950, MP =     1, Overkill =   4950, Str =  36, Def =  40, Mag =  46, MDef =  40, Agi =  32, Luck =  15, Eva =   0, Acc =   1 }),
            new(199, "Warrior Monk", // variant; base row in Bevelle
                new() { HP =   2100, MP =    20, Overkill =   2100, Str =  26, Def =   1, Mag =  28, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new(200, "Fallen Monk", // variant; base row in ZanarkandDome
                new() { HP =   4950, MP =     1, Overkill =   4950, Str =  36, Def =  40, Mag =  46, MDef =  40, Agi =  26, Luck =  15, Eva =   0, Acc =   1 }),
            new(201, "PuPu",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(202, "Magic Urn", // variant; base row in CalmLands
                new() { HP = 1500000, MP =  9999, Overkill = 999999, Str =  10, Def = 255, Mag =  56, MDef = 255, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(203, "Magic Urn",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(204, "Magic Urn",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(205, "Magic Urn",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(206, "Magic Urn",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(207, "Qactuar", // variant; base row in ThunderPlains
                new() { HP =    750, MP =     1, Overkill =    750, Str =  24, Def =   1, Mag =   1, MDef = 255, Agi =  18, Luck =  15, Eva =  17, Acc =   1 }),
            new(208, "Cactuar", // variant; base row in Bikanel
                new() { HP =   1200, MP =     1, Overkill =   1200, Str =  29, Def =   1, Mag =   1, MDef = 255, Agi =  29, Luck =  15, Eva =  20, Acc =   1 }),
            new(209, "Larva", // variant; base row in ThunderPlains
                new() { HP =   2245, MP =  1000, Overkill =    924, Str =  14, Def =  40, Mag =  26, MDef =  45, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new(210, "Barbatos", // variant; base row in InsideSin
                new() { HP = 142500, MP =   480, Overkill =  13560, Str =  53, Def = 100, Mag =  53, MDef =  60, Agi =  34, Luck =  15, Eva =   0, Acc =   1 }),
            new(211, "???", // variant; base row in Moonflow
                new() { HP =      1, MP =     1, Overkill =  99999, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(212, "Wendigo", // variant; base row in MacalaniaLake
                new() { HP =  27000, MP =    32, Overkill =   1432, Str =  51, Def =   1, Mag =   1, MDef =   1, Agi =  22, Luck =  15, Eva =   0, Acc =   1 }),
            new(213, "Guado Guardian", // variant; base row in MacalaniaLake
                new() { HP =   1800, MP =   330, Overkill =   1432, Str =  10, Def =   1, Mag =  19, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(214, "Funguar", // variant; base row in MushroomRock
                new() { HP =    810, MP =    60, Overkill =    810, Str =  10, Def =   1, Mag =  36, MDef =   1, Agi =   5, Luck =  15, Eva =   0, Acc =   1 }),
            new(215, "Thorn", // variant; base row in CalmLands
                new() { HP =   6120, MP =   120, Overkill =   4060, Str =  10, Def =   1, Mag =  35, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new(216, "Exoray", // variant; base row in InsideSin
                new() { HP =  11100, MP =   300, Overkill =  11100, Str =  10, Def =   1, Mag =  33, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new(217, "Xiphos", // variant; base row in MacalaniaForest
                new() { HP =   4050, MP =     5, Overkill =   1432, Str =  26, Def =   1, Mag =   1, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new(218, "Puroboros", // variant; base row in OmegaRuins
                new() { HP =  30000, MP =   180, Overkill =  13560, Str =  51, Def =  60, Mag =  45, MDef =  20, Agi =  34, Luck =  15, Eva =   0, Acc =   1 }),
            new(219, "Spirit", // variant; base row in OmegaRuins
                new() { HP =  15000, MP =   700, Overkill =  13560, Str =  10, Def =  90, Mag =  59, MDef =  30, Agi =  29, Luck =  15, Eva =   0, Acc =   1 }),
            new(220, "Wraith", // variant; base row in InsideSin
                new() { HP =  33335, MP =  3500, Overkill =  13560, Str =  10, Def = 150, Mag =  33, MDef =  50, Agi =  30, Luck =  15, Eva =   0, Acc =   1 }),
            new(221, "Sandragora", // variant; base row in Bikanel
                new() { HP =  19125, MP =     3, Overkill =   1432, Str =  32, Def =   1, Mag =   1, MDef =   1, Agi =  14, Luck =  15, Eva =   0, Acc =   1 }),
            new(222, "Guado Guardian", // variant; base row in AlBhedHome
                new() { HP =   3900, MP =   600, Overkill =   1432, Str =  10, Def =   1, Mag =  33, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(223, "Tonberry", // variant; base row in CalmLands
                new() { HP =  20250, MP =     1, Overkill =   4060, Str =  51, Def =  10, Mag =  60, MDef =  10, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new(224, "Master Tonberry", // variant; base row in OmegaRuins
                new() { HP =  72000, MP =     1, Overkill =  13560, Str =  59, Def =  40, Mag =  73, MDef =  40, Agi =  25, Luck =  15, Eva =   0, Acc =   1 }),
            new(225, "Evil Eye", // variant; base row in AlBhedHome
                new() { HP =    645, MP =   310, Overkill =    645, Str =  10, Def =   1, Mag =  35, MDef = 120, Agi =  20, Luck =  15, Eva =  13, Acc =   1 }),
            new(226, "Bomb", // variant; base row in AlBhedHome
                new() { HP =   3300, MP =    45, Overkill =   1432, Str =  26, Def =   1, Mag =  24, MDef =   1, Agi =  13, Luck =  15, Eva =   0, Acc =   1 }),
            new(227, "Chimera", // variant; base row in AlBhedHome
                new() { HP =  13500, MP =   200, Overkill =   1432, Str =  38, Def =   1, Mag =  35, MDef =   1, Agi =  12, Luck =  15, Eva =   0, Acc =   1 }),
            new(228, "Dual Horn", // variant; base row in AlBhedHome
                new() { HP =   5690, MP =    22, Overkill =   1432, Str =  34, Def =   1, Mag =  11, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new(229, "Defender X", // variant; base row in CalmLands
                new() { HP =  96000, MP =     1, Overkill =   4060, Str =  53, Def =  30, Mag =   7, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(230, "Garuda", // variant; base row in Besaid
                new() { HP =   2100, MP =    50, Overkill =   2100, Str =  17, Def =   1, Mag =  14, MDef =   1, Agi =   8, Luck =  15, Eva =   0, Acc =   1 }),
            new(231, "Dingo", // variant; base row in Besaid
                new() { HP =    190, MP =    10, Overkill =    188, Str =  17, Def =   1, Mag =   1, MDef = 120, Agi =  12, Luck =  15, Eva =   5, Acc =   1 }),
            new(232, "Water Flan", // variant; base row in Besaid
                new() { HP =    480, MP =    30, Overkill =    480, Str =  10, Def = 120, Mag =  21, MDef =   1, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(233, "Condor", // variant; base row in Besaid
                new() { HP =    140, MP =    35, Overkill =    143, Str =  14, Def =   1, Mag =   1, MDef =   1, Agi =  13, Luck =  15, Eva =  10, Acc =   1 }),
            new(234, "Ragora", // variant; base row in Kilika
                new() { HP =    780, MP =    15, Overkill =   1170, Str =  23, Def =   1, Mag =   1, MDef =   1, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new(235, "Raldo", // variant; base row in MiihenHighroad
                new() { HP =    360, MP =    10, Overkill =    360, Str =  24, Def =   1, Mag =   1, MDef = 120, Agi =   6, Luck =  15, Eva =   0, Acc =   1 }),
            new(236, "Bunyip", // variant; base row in Moonflow
                new() { HP =    600, MP =    15, Overkill =    600, Str =  28, Def =   1, Mag =   1, MDef = 120, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(237, "???", // variant; base row in Moonflow
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(238, "Zu", // variant; base row in Bikanel
                new() { HP =  18000, MP =    50, Overkill =  12000, Str =  41, Def =  20, Mag =  42, MDef =  20, Agi =  10, Luck =  15, Eva =   0, Acc =   1 }),
            new(239, "Zaurus", // variant; base row in OmegaRuins
                new() { HP =  11775, MP =     1, Overkill =  11775, Str =  48, Def =  50, Mag =   1, MDef = 150, Agi =  55, Luck =  15, Eva =  14, Acc =   1 }),
            new(240, "Halma", // variant; base row in OmegaRuins
                new() { HP =  19500, MP =     1, Overkill =  13560, Str =  58, Def =  30, Mag =   1, MDef = 150, Agi =  28, Luck =  15, Eva =   0, Acc =   1 }),
            new(241, "Aqua Flan", // variant; base row in BevelleTemple
                new() { HP =   3040, MP =     1, Overkill =   3038, Str =  10, Def = 100, Mag =  31, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   1 }),
            new(242, "Floating Death", // variant; base row in OmegaRuins
                new() { HP =  10050, MP =   520, Overkill =  10050, Str =  10, Def =  10, Mag =  66, MDef = 150, Agi =  40, Luck =  15, Eva =  18, Acc =   1 }),
            new(243, "Maze Larva", // variant; base row in BevelleTemple
                new() { HP =   3335, MP =  1111, Overkill =   2108, Str =  15, Def =  40, Mag =  33, MDef =  45, Agi =  17, Luck =  15, Eva =   0, Acc =   1 }),
            new(244, "Machea", // variant; base row in OmegaRuins
                new() { HP =  27000, MP =    59, Overkill =  13560, Str =  51, Def =  70, Mag =   1, MDef =  30, Agi =  47, Luck =  15, Eva =   0, Acc =   1 }),
            new(245, "Cave Iguion", // variant; base row in BevelleTemple
                new() { HP =    825, MP =     1, Overkill =    825, Str =  31, Def =   1, Mag =   1, MDef = 120, Agi =  25, Luck =  15, Eva =   9, Acc =   1 }),
            new(246, "Swamp Mafdet", // variant; base row in BevelleTemple
                new() { HP =   1275, MP =     1, Overkill =   1275, Str =  38, Def =   1, Mag =   1, MDef = 120, Agi =   7, Luck =  15, Eva =   0, Acc =   1 }),
            new(247, "Bat Eye", // variant; base row in BevelleTemple
                new() { HP =    570, MP =   280, Overkill =    570, Str =  10, Def =   1, Mag =  41, MDef = 120, Agi =  19, Luck =  15, Eva =  13, Acc =   1 }),
            new(248, "Isaaru", // variant; base row in BevelleTemple
                new() { HP =     15, MP =     1, Overkill =     10, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(249, "Mira", // variant; base row in CalmLands
                new() { HP =     15, MP =     1, Overkill =     10, Str =  12, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   2, Acc =  12 }),
            new(250, "Belgemine", // variant; base row in MiihenHighroad
                new() { HP =     15, MP =     1, Overkill =     10, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(251, "Mimic", // variant; base row in OmegaRuins
                new() { HP =  90000, MP =    10, Overkill =  13560, Str =  68, Def =   1, Mag =  36, MDef =   1, Agi =  30, Luck =  15, Eva =   0, Acc =   1 }),
            new(252, "Mimic", // variant; base row in OmegaRuins
                new() { HP =  60000, MP =    10, Overkill =  13560, Str =  42, Def = 150, Mag =  53, MDef = 150, Agi =  35, Luck =  15, Eva =   0, Acc =   1 }),
            new(253, "Mimic", // variant; base row in OmegaRuins
                new() { HP =  60000, MP =    10, Overkill =  13560, Str =  53, Def = 255, Mag =  16, MDef =   1, Agi =  26, Luck =  15, Eva =   0, Acc =   1 }),
            new(254, "Wing", // variant; base row in BevelleTemple
                new() { HP =  18000, MP =  1000, Overkill =   2550, Str =  26, Def =  10, Mag =  25, MDef =  10, Agi =  25, Luck =  15, Eva =   0, Acc =   1 }),
            new(255, "Magic Urn", // variant; base row in Airship
                new() { HP = 1500000, MP =  9999, Overkill = 999999, Str =  10, Def = 255, Mag =   1, MDef = 255, Agi =   1, Luck =   1, Eva =   0, Acc =   1 }),
            new(256, "Mimic", // variant; base row in OmegaRuins
                new() { HP =  60000, MP =    10, Overkill =  13560, Str =  53, Def =   1, Mag =  82, MDef = 255, Agi =  26, Luck =  15, Eva =   0, Acc =   1 }),
            new(257, "Mimic Parts",
                new() { HP =      1, MP =     0, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(258, "Valefor",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(259, "Ifrit", // variant; base row in MushroomRock
                new() { HP =   5250, MP =   200, Overkill =    560, Str =  23, Def =   1, Mag =  25, MDef =   1, Agi =  16, Luck =  15, Eva =   0, Acc =   1 }),
            new(260, "Mimic Parts",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(261, "Mimic Parts",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(262, "Mimic Parts",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(263, "Rifle", // variant; base row in BevelleTemple
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(264, "Fire Rifle", // variant; base row in Bevelle
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(265, "Anima", // variant; base row in RemiemTemple
                new() { HP =  81000, MP =  3000, Overkill =  54000, Str =  48, Def =   1, Mag =  84, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =   1 }),
            new(266, "Koma Inu", // variant; base row in CalmLands
                new() { HP =      1, MP =     1, Overkill =      1, Str =  32, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(267, "Anima",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(268, "Anima",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(269, "Katana",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(270, "Kozuka",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(271, "Shuriken",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(272, "Head",
                new() { HP = 120000, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =  96, Luck =  15, Eva =   0, Acc =   1 }),
            new(273, "Arm",
                new() { HP = 120000, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =  96, Luck =  15, Eva =   0, Acc =   1 }),
            new(276, "Nemesis", // Monster Arena creation
                new() { HP = 15000000, MP =  9999, Overkill =  99999, Str = 255, Def = 150, Mag = 255, MDef = 150, Agi = 240, Luck =   1, Eva =   0, Acc = 180 }),
            new(277, "Catastrophe", // Monster Arena creation
                new() { HP = 3300000, MP =   380, Overkill =  99999, Str = 151, Def =  80, Mag = 108, MDef =  80, Agi =  41, Luck =  15, Eva =   0, Acc = 180 }),
            new(278, "None",
                new() { HP =      1, MP =     1, Overkill =      1, Str =  10, Def =   1, Mag =   1, MDef =   1, Agi =   1, Luck =  15, Eva =   0, Acc =   1 }),
            new(279, "Earth Eater", // Monster Arena creation
                new() { HP = 1950000, MP =    30, Overkill =  99999, Str = 147, Def = 200, Mag = 255, MDef = 210, Agi =  56, Luck =  15, Eva =   0, Acc = 144 }),
            new(280, "Ultima Buster", // Monster Arena creation
                new() { HP = 7500000, MP =   140, Overkill =  99999, Str = 212, Def =  60, Mag = 251, MDef =  71, Agi =  86, Luck =  15, Eva =   0, Acc = 156 }),
            new(281, "Greater Sphere", // Monster Arena creation
                new() { HP = 2250000, MP =   999, Overkill =  99999, Str = 110, Def = 130, Mag = 144, MDef = 120, Agi =  66, Luck =  15, Eva =   0, Acc = 240 }),
            new(282, "Th'uban", // Monster Arena creation
                new() { HP = 4500000, MP =    85, Overkill =  99999, Str = 129, Def =  80, Mag = 255, MDef =  80, Agi =  64, Luck =  15, Eva =   0, Acc = 216 }),
            new(283, "Shinryu", // Monster Arena creation
                new() { HP = 3000000, MP =    72, Overkill =  99999, Str = 116, Def =  60, Mag = 121, MDef =  98, Agi =  84, Luck =  15, Eva =   0, Acc = 240 }),
            new(284, "Fist", // variant; base row in MiihenHighroad
                new() { HP =  12000, MP =   600, Overkill =   2550, Str =  29, Def =  10, Mag =  29, MDef =   1, Agi =  22, Luck =  15, Eva =   0, Acc =   1 }),
            new(285, "Ixion", // variant; base row in Moonflow
                new() { HP =   9000, MP =   450, Overkill =    924, Str =  28, Def =   1, Mag =  32, MDef =   1, Agi =  20, Luck =  15, Eva =   0, Acc =   1 }),
            new(286, "Shiva", // variant; base row in CalmLands
                new() { HP =  22500, MP =   900, Overkill =   1432, Str =  26, Def = 180, Mag =  28, MDef = 180, Agi =  25, Luck =  15, Eva =   0, Acc =   1 }),
            new(287, "Sword", // variant; base row in BevelleTemple
                new() { HP =  30000, MP =  1500, Overkill =   2550, Str =  39, Def =   1, Mag =  53, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(288, "Yojimbo", // variant; base row in CalmLands
                new() { HP =  49500, MP =  2000, Overkill =   4060, Str =  43, Def =  80, Mag =  49, MDef =   1, Agi =  38, Luck =  15, Eva =   0, Acc =   1 }),
            new(289, "Sandy", // variant; base row in RemiemTemple
                new() { HP =  52500, MP =  3000, Overkill =  35000, Str =  44, Def =   1, Mag =  25, MDef =   1, Agi =  29, Luck =  15, Eva =   0, Acc =   1 }),
            new(290, "Cindy", // variant; base row in RemiemTemple
                new() { HP =  72000, MP =  8000, Overkill =  48000, Str =  61, Def =   1, Mag =  53, MDef =   1, Agi =  18, Luck =  15, Eva =   0, Acc =   1 }),
            new(291, "Mindy", // variant; base row in RemiemTemple
                new() { HP =  30000, MP =  7000, Overkill =  20000, Str =  27, Def =   1, Mag =  39, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   1 }),
            new(292, "Tanket", // Monster Arena creation
                new() { HP = 1350000, MP =     0, Overkill =  10000, Str = 130, Def = 100, Mag =   4, MDef = 250, Agi =  49, Luck =  15, Eva =   0, Acc = 120 }),
            new(293, "Vidatu", // Monster Arena creation
                new() { HP = 142500, MP =   840, Overkill =  10000, Str =  16, Def = 230, Mag = 108, MDef = 230, Agi =  40, Luck =  15, Eva =  80, Acc = 132 }),
            new(294, "Fenrir", // Monster Arena creation
                new() { HP = 1275000, MP =   300, Overkill =  99999, Str =  92, Def =  40, Mag =  16, MDef = 165, Agi = 240, Luck =  30, Eva =  60, Acc = 240 }),
            new(295, "Jumbo Flan", // Monster Arena creation
                new() { HP = 1950000, MP =   999, Overkill =  99999, Str =  10, Def = 255, Mag = 138, MDef =  80, Agi =  72, Luck =  15, Eva =   0, Acc =   1 }),
            new(296, "Ornitholestes", // Monster Arena creation
                new() { HP = 1200000, MP =   300, Overkill =  99999, Str = 105, Def =  55, Mag =  42, MDef = 170, Agi = 156, Luck =  20, Eva =  80, Acc = 240 }),
            new(297, "Pteryx", // Monster Arena creation
                new() { HP = 150000, MP =     0, Overkill =  99999, Str = 113, Def = 100, Mag =   7, MDef = 100, Agi =  72, Luck =  15, Eva =  60, Acc = 240 }),
            new(298, "Hornet", // Monster Arena creation
                new() { HP = 930000, MP =   180, Overkill =  50000, Str =  79, Def =  70, Mag = 124, MDef =  95, Agi = 122, Luck =  33, Eva =  17, Acc = 192 }),
            new(299, "One-Eye", // Monster Arena creation
                new() { HP = 225000, MP =   270, Overkill =  15000, Str =  69, Def =  58, Mag = 108, MDef = 183, Agi =  46, Luck =  15, Eva =  10, Acc = 102 }),
            new(300, "Stratoavis", // Monster Arena creation
                new() { HP = 480000, MP =   115, Overkill =  10000, Str =  92, Def =  41, Mag =  45, MDef =  82, Agi =  38, Luck =  18, Eva =   5, Acc = 120 }),
            new(301, "Abyss Worm", // Monster Arena creation
                new() { HP = 720000, MP =   200, Overkill =  12000, Str =  76, Def =  24, Mag = 131, MDef =  63, Agi =  26, Luck =  15, Eva =   0, Acc = 144 }),
            new(302, "Juggernaut", // Monster Arena creation
                new() { HP = 1800000, MP =    20, Overkill =  15000, Str = 123, Def = 140, Mag =  98, MDef =  62, Agi =  50, Luck =  15, Eva =   0, Acc = 180 }),
            new(303, "Fafnir", // Monster Arena creation
                new() { HP = 1650000, MP =    30, Overkill =  13000, Str =  96, Def =  30, Mag = 154, MDef = 130, Agi =  46, Luck =  15, Eva =   0, Acc = 192 }),
            new(304, "Malboro Menace", // Monster Arena creation
                new() { HP = 960000, MP =   200, Overkill =  12000, Str =  76, Def =  24, Mag =  74, MDef =  63, Agi =  41, Luck =  15, Eva =   0, Acc = 144 }),
            new(305, "Kottos", // Monster Arena creation
                new() { HP = 660000, MP =    20, Overkill =  15000, Str = 111, Def =  60, Mag =  16, MDef =   1, Agi =  43, Luck =  25, Eva =   0, Acc = 180 }),
            new(306, "Nega Elemental", // Monster Arena creation
                new() { HP = 1950000, MP =    20, Overkill =  15000, Str =  10, Def = 140, Mag = 113, MDef =  62, Agi =  53, Luck =  15, Eva =   0, Acc = 180 }),
            new(307, "Catoblepas", // Monster Arena creation
                new() { HP = 825000, MP =   160, Overkill =  10000, Str =  96, Def =  33, Mag =  82, MDef =  27, Agi =  56, Luck =  15, Eva =   0, Acc = 216 }),
            new(308, "Chimerageist", // Monster Arena creation
                new() { HP = 180000, MP =    30, Overkill =  10000, Str =  83, Def =  10, Mag =  96, MDef =  10, Agi =  35, Luck =  15, Eva =   0, Acc = 216 }),
            new(309, "Coeurlregina", // Monster Arena creation
                new() { HP = 570000, MP =    80, Overkill =  10000, Str =  10, Def =  40, Mag =  98, MDef =  40, Agi =  90, Luck =  15, Eva =   0, Acc = 120 }),
            new(310, "Ironclad", // Monster Arena creation
                new() { HP = 3000000, MP =     0, Overkill =  99999, Str = 126, Def = 220, Mag =   1, MDef = 180, Agi =  78, Luck =  15, Eva =   0, Acc = 216 }),
            new(311, "Jormungand", // Monster Arena creation
                new() { HP = 780000, MP =    63, Overkill =  10000, Str =  97, Def =  33, Mag = 113, MDef = 186, Agi =  64, Luck =  15, Eva =   6, Acc = 156 }),
            new(312, "Abaddon", // Monster Arena creation
                new() { HP = 570000, MP =   780, Overkill =  10000, Str =  51, Def = 180, Mag = 134, MDef = 160, Agi = 144, Luck =  15, Eva =   0, Acc = 156 }),
            new(313, "Bomb King", // Monster Arena creation
                new() { HP = 720000, MP =   780, Overkill =  10000, Str =  92, Def = 200, Mag = 100, MDef = 200, Agi =  55, Luck =  15, Eva =   0, Acc = 180 }),
            new(314, "Cactuar King", // Monster Arena creation
                new() { HP = 150000, MP =     0, Overkill =  10000, Str = 255, Def = 100, Mag = 255, MDef = 255, Agi =  96, Luck =  15, Eva = 240, Acc = 216 }),
            new(315, "Vorban", // Monster Arena creation
                new() { HP = 945000, MP =   120, Overkill =  10000, Str = 120, Def = 100, Mag = 106, MDef = 100, Agi =  40, Luck =  15, Eva =   0, Acc =  96 }),
            new(316, "Sleep Sprout", // Monster Arena creation
                new() { HP = 147000, MP =   820, Overkill =  10000, Str =  10, Def = 167, Mag = 158, MDef = 203, Agi =  31, Luck =  15, Eva =   0, Acc =   1 }),
            new(317, "Don Tonberry", // Monster Arena creation
                new() { HP = 720000, MP =   120, Overkill =  10000, Str = 120, Def = 100, Mag = 106, MDef = 100, Agi =  44, Luck =  15, Eva =   0, Acc =  96 }),
            new(318, "Espada", // Monster Arena creation
                new() { HP = 420000, MP =   120, Overkill =  15000, Str =  56, Def = 100, Mag =  43, MDef = 160, Agi =  61, Luck =  15, Eva =  12, Acc = 120 }),
        ]),

        // === TestToriyama ===
        (Areas.TestToriyama,
        [
            new(  5, "Shred", // variant; base row in CalmLands
                new() { HP =  14625, MP =    30, Overkill =   2925, Str =  58, Def =   1, Mag =   1, MDef = 180, Agi =  19, Luck =  15, Eva =   0, Acc =   3 }),
            new( 14, "Skoll", // variant; base row in CalmLands
                new() { HP =   7500, MP =    60, Overkill =   1500, Str =  47, Def =   1, Mag =   1, MDef = 180, Agi =  53, Luck =  15, Eva =  10, Acc =   3 }),
            new( 20, "Flame Flan", // variant; base row in CalmLands
                new() { HP =  11250, MP =   200, Overkill =   2250, Str =  15, Def = 180, Mag =  37, MDef =   1, Agi =  11, Luck =  15, Eva =   0, Acc =   3 }),
            new( 34, "Nebiros", // variant; base row in CalmLands
                new() { HP =   5250, MP =    65, Overkill =   1050, Str =  41, Def =   1, Mag =   1, MDef =   1, Agi =  42, Luck =  15, Eva =  16, Acc =   3 }),
            new( 50, "Ghost", // variant; base row in CalmLands
                new() { HP =  23997, MP =   350, Overkill =   4060, Str =  13, Def = 120, Mag =  55, MDef =   1, Agi =  24, Luck =  15, Eva =   0, Acc =   2 }),
            new( 64, "Malboro", // variant; base row in CalmLands
                new() { HP = 135000, MP =     1, Overkill =   4060, Str =  53, Def =   1, Mag =  60, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   3 }),
            new( 66, "Ogre", // variant; base row in CalmLands
                new() { HP =  28200, MP =     3, Overkill =   4060, Str =  47, Def =   1, Mag =   1, MDef =   1, Agi =  32, Luck =  15, Eva =   0, Acc =   3 }),
            new( 88, "Chimera Brain", // variant; base row in CalmLands
                new() { HP =  29400, MP =   250, Overkill =   4060, Str =  52, Def =  10, Mag =  60, MDef =  10, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new( 89, "Coeurl", // variant; base row in CalmLands
                new() { HP =  18000, MP =   480, Overkill =   4060, Str =  63, Def =   1, Mag =  55, MDef =  40, Agi =  34, Luck =  15, Eva =   0, Acc =   3 }),
            new( 92, "Mech Scouter", // variant; base row in CalmLands
                new() { HP =  13750, MP =     1, Overkill =   4125, Str =  50, Def =   1, Mag =   1, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new( 93, "Mech Scouter", // variant; base row in CalmLands
                new() { HP =  13750, MP =     1, Overkill =   4125, Str =  50, Def =   1, Mag =   1, MDef =   1, Agi =  27, Luck =  15, Eva =   0, Acc =   3 }),
            new(186, "Anacondaur", // variant; base row in CalmLands
                new() { HP =  29000, MP =    70, Overkill =   4060, Str =  45, Def =   1, Mag =  64, MDef =   1, Agi =  30, Luck =  15, Eva =   0, Acc =   3 }),
            new(222, "Guado Guardian", // variant; base row in AlBhedHome
                new() { HP =  10400, MP =   600, Overkill =   1432, Str =  13, Def =   1, Mag =  40, MDef =   1, Agi =  34, Luck =  15, Eva =   0, Acc =   2 }),
            new(225, "Evil Eye", // variant; base row in AlBhedHome
                new() { HP =   2580, MP =   310, Overkill =    645, Str =  13, Def =   1, Mag =  41, MDef = 120, Agi =  29, Luck =  15, Eva =  13, Acc =   2 }),
            new(226, "Bomb", // variant; base row in AlBhedHome
                new() { HP =   8800, MP =    45, Overkill =   1432, Str =  31, Def =   1, Mag =  28, MDef =   1, Agi =  19, Luck =  15, Eva =   0, Acc =   2 }),
            new(227, "Chimera", // variant; base row in AlBhedHome
                new() { HP =  36000, MP =   200, Overkill =   1432, Str =  46, Def =   1, Mag =  41, MDef =   1, Agi =  17, Luck =  15, Eva =   0, Acc =   2 }),
            new(228, "Dual Horn", // variant; base row in AlBhedHome
                new() { HP =  15180, MP =    22, Overkill =   1432, Str =  41, Def =   1, Mag =  13, MDef =   1, Agi =  29, Luck =  15, Eva =   0, Acc =   2 }),
        ]),
    ];
}
