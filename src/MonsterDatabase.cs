using System;
using System.Collections.Generic;
using System.Linq;

namespace ffx_doom;

/// <summary>
/// Monster statistics data structure
/// </summary>
public class MonsterStats
{
    public string Name { get; set; } = "";
    public Areas Area { get; set; }
    public int HP { get; set; }
    public int OverkillHP { get; set; }
    public int MP { get; set; }
    public int AP { get; set; }
    public int Str { get; set; }
    public int Mag { get; set; }
    public int Def { get; set; }
    public int MDef { get; set; }
    public int Acc { get; set; }
    public int Agl { get; set; }
    public int Eva { get; set; }
    public int Luck { get; set; }
    public int ZanmatoLv { get; set; }
    public int Gil { get; set; }
    public bool IsBoss { get; set; }
}

/// <summary>
/// Static database of FFX monsters - vanilla values extracted from the game files of the Steam version
/// (2026-09-10 build): stats from battle/mon/_mXXX/mXXX.bin, English names from the new_uspc kernel,
/// areas from the battle formations (battle/btl/), whose first 4 letters are the field name getArea() reads.
/// Monster Arena (BattleSim) and test battles are not included.
/// Use GetMonster(hp, area) to lookup monsters by HP and area (matching patches.cs logic)
/// </summary>
public static class MonsterDatabase
{
    private static readonly List<MonsterStats> _monsters = new();
    
    static MonsterDatabase()
    {
        InitializeBosses();
        InitializeRegularEnemies();
    }

    /// <summary>
    /// Get monster by HP and Area (matches patches.cs identification logic)
    /// </summary>
    public static MonsterStats? GetMonster(int hp, Areas area)
    {
        return _monsters.FirstOrDefault(m => m.HP == hp && m.Area == area);
    }

    /// <summary>
    /// Get monster by HP and area string name
    /// </summary>
    public static MonsterStats? GetMonster(int hp, string areaName)
    {
        return _monsters.FirstOrDefault(m => m.HP == hp && m.Area.ToString() == areaName);
    }

    /// <summary>
    /// Get all monsters in an area
    /// </summary>
    public static IEnumerable<MonsterStats> GetMonstersByArea(Areas area)
    {
        return _monsters.Where(m => m.Area == area);
    }

    /// <summary>
    /// Get all bosses
    /// </summary>
    public static IEnumerable<MonsterStats> GetBosses()
    {
        return _monsters.Where(m => m.IsBoss);
    }

    private static void Add(string name, Areas area, int hp, int okHp, int mp, int ap,
        int str, int mag, int def, int mdef, int acc, int agl, int eva, int luck, int zanLv, int gil, bool boss = false)
    {
        _monsters.Add(new MonsterStats
        {
            Name = name, Area = area, HP = hp, OverkillHP = okHp, MP = mp, AP = ap,
            Str = str, Mag = mag, Def = def, MDef = mdef, Acc = acc, Agl = agl, Eva = eva, Luck = luck,
            ZanmatoLv = zanLv, Gil = gil, IsBoss = boss
        });
    }

    private static void InitializeBosses()
    {
        // Monsters fought only in battles you cannot escape (bosses and scripted fights), by area, then HP
        // Format: Name, Area, HP, OverkillHP, MP, AP, Str, Mag, Def, MDef, Acc, Agl, Eva, Luck, ZanmatoLv, Gil, IsBoss

        // === DreamZanarkand ===
        Add("Sinscale", Areas.DreamZanarkand, 100, 500, 0, 0, 5, 0, 0, 0, 0, 8, 0, 0, 4, 0, true); // m147, m148
        Add("Tanker", Areas.DreamZanarkand, 1000, 1000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m170
        Add("Sinspawn Ammes", Areas.DreamZanarkand, 2400, 1000, 400, 0, 1, 5, 0, 0, 0, 9, 0, 10, 1, 0, true); // m159

        // === BaajTemple ===
        Add("Sahagin", Areas.BaajTemple, 100, 200, 5, 0, 3, 0, 0, 0, 25, 5, 0, 0, 1, 0, true); // m155
        Add("Klikk", Areas.BaajTemple, 1500, 400, 5, 5, 14, 0, 0, 0, 50, 4, 0, 15, 1, 50, true); // m158
        Add("Geosgaeno", Areas.BaajTemple, 32767, 32767, 128, 4200, 36, 40, 50, 50, 50, 48, 0, 15, 4, 1000, true); // m109

        // === CidShip ===
        Add("Tros", Areas.CidShip, 2200, 600, 10, 8, 10, 0, 0, 0, 20, 12, 0, 15, 4, 100, true); // m101; name missing in the kernel
        Add("Oblitzerator", Areas.CidShip, 6000, 600, 10, 36, 16, 0, 0, 0, 10, 1, 0, 0, 4, 580, true); // m110
        Add("Crane", Areas.CidShip, 65535, 65535, 0, 0, 0, 0, 0, 0, 20, 0, 100, 0, 4, 0, true); // m133

        // === Besaid ===
        Add("Condor", Areas.Besaid, 95, 143, 35, 2, 10, 0, 0, 0, 0, 11, 10, 15, 1, 12, true); // m233
        Add("Water Flan", Areas.Besaid, 320, 480, 30, 2, 3, 15, 120, 0, 0, 5, 0, 15, 1, 18, true); // m232
        Add("Kimahri", Areas.Besaid, 750, 300, 10, 3, 10, 8, 15, 5, 10, 15, 0, 15, 4, 100, true); // m112; name missing in the kernel
        Add("Garuda", Areas.Besaid, 1400, 2100, 50, 8, 13, 10, 0, 0, 0, 7, 0, 15, 1, 30, true); // m230
        Add("Phlegyas", Areas.Besaid, 1680, 2108, 50, 650, 26, 33, 0, 20, 0, 12, 0, 15, 1, 410, true); // m051
        Add("Kimahri Weapon", Areas.Besaid, 4649, 4649, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 4, 0, true); // m144
        Add("Dark Valefor", Areas.Besaid, 800000, 99999, 999, 10000, 148, 186, 120, 220, 250, 105, 10, 48, 5, 0, true); // m334

        // === ShipLiki ===
        Add("Sinscale", Areas.ShipLiki, 100, 300, 0, 2, 11, 0, 0, 0, 100, 1, 0, 0, 1, 24, true); // m115
        Add("Sinscale", Areas.ShipLiki, 200, 400, 0, 2, 13, 0, 0, 0, 0, 12, 0, 0, 1, 22, true); // m107
        Add("Sin", Areas.ShipLiki, 2000, 1000, 100, 10, 1, 0, 0, 0, 0, 6, 0, 15, 4, 100, true); // m113
        Add("Sinspawn Echuilles", Areas.ShipLiki, 2000, 400, 20, 12, 10, 15, 0, 0, 15, 5, 0, 15, 4, 115, true); // m114

        // === Kilika ===
        Add("Geneaux's Tentacle", Areas.Kilika, 450, 500, 10, 5, 14, 0, 0, 0, 20, 10, 0, 10, 4, 30, true); // m103
        Add("Ragora", Areas.Kilika, 520, 1170, 15, 20, 18, 0, 0, 0, 0, 8, 0, 15, 1, 48, true); // m234
        Add("Sinspawn Geneaux", Areas.Kilika, 3000, 900, 30, 48, 15, 10, 0, 0, 100, 7, 0, 0, 4, 300, true); // m102
        Add("Lord Ochu", Areas.Kilika, 4649, 800, 39, 40, 15, 23, 0, 0, 10, 8, 0, 20, 1, 420, true); // m153

        // === Luca ===
        Add("Sahagin Chief", Areas.Luca, 170, 340, 5, 2, 12, 0, 0, 0, 25, 8, 0, 0, 1, 20, true); // m156
        Add("Vouivre", Areas.Luca, 255, 500, 1, 14, 20, 0, 0, 0, 25, 3, 0, 0, 1, 50, true); // m151
        Add("Worker", Areas.Luca, 300, 600, 1, 7, 12, 0, 100, 0, 15, 10, 0, 15, 1, 85, true); // m152
        Add("Garuda", Areas.Luca, 1800, 500, 10, 28, 18, 12, 0, 0, 20, 10, 0, 15, 1, 0, true); // m157

        // === MiihenHighroad ===
        Add("Belgemine", Areas.MiihenHighroad, 10, 10, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m250
        Add("Ifrit (Belgemine)", Areas.MiihenHighroad, 8000, 2550, 600, 0, 23, 21, 10, 0, 0, 18, 0, 15, 1, 0, true); // m284; kernel name "Fist"
        Add("Chocobo Eater", Areas.MiihenHighroad, 10000, 800, 5, 90, 25, 20, 25, 35, 25, 12, 0, 15, 4, 970, true); // m104

        // === MushroomRock ===
        Add("Belgemine", Areas.MushroomRock, 10, 10, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m250
        Add("Arm", Areas.MushroomRock, 800, 500, 1, 37, 1, 0, 0, 0, 0, 0, 0, 0, 4, 300, true); // m161
        Add("Ifrit", Areas.MushroomRock, 3500, 560, 200, 0, 18, 18, 0, 0, 0, 13, 0, 15, 1, 0, true); // m259
        Add("Head", Areas.MushroomRock, 4000, 800, 200, 48, 1, 0, 0, 0, 0, 15, 0, 0, 4, 200, true); // m160
        Add("Sinspawn Gui", Areas.MushroomRock, 12000, 800, 30, 400, 29, 20, 0, 30, 100, 10, 0, 15, 4, 1000, true); // m117
        Add("Dark Mindy", Areas.MushroomRock, 2000000, 99999, 999, 10000, 148, 248, 187, 132, 255, 233, 240, 130, 5, 0, true); // m343
        Add("Dark Sandy", Areas.MushroomRock, 2500000, 99999, 999, 10000, 186, 207, 201, 168, 255, 201, 100, 80, 5, 0, true); // m342
        Add("Dark Cindy", Areas.MushroomRock, 3000000, 99999, 999, 10000, 175, 171, 223, 105, 255, 185, 0, 40, 5, 0, true); // m341

        // === Moonflow ===
        Add("Belgemine", Areas.Moonflow, 10, 10, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m250
        Add("Extractor", Areas.Moonflow, 4000, 600, 10, 660, 23, 15, 0, 0, 30, 15, 0, 15, 4, 2400, true); // m111
        Add("Ixion", Areas.Moonflow, 6000, 924, 450, 0, 22, 23, 0, 0, 0, 17, 0, 15, 1, 0, true); // m285

        // === ThunderPlains ===
        Add("Dark Ixion", Areas.ThunderPlains, 1200000, 99999, 999, 20000, 176, 133, 220, 188, 250, 180, 0, 36, 5, 0, true); // m336

        // === MacalaniaForest ===
        Add("Spherimorph", Areas.MacalaniaForest, 12000, 2000, 100, 3240, 20, 20, 100, 0, 30, 15, 0, 15, 4, 4000, true); // m121

        // === MacalaniaLake ===
        Add("Negator", Areas.MacalaniaLake, 1000, 1000, 1, 220, 1, 0, 0, 0, 0, 0, 0, 0, 4, 300, true); // m123
        Add("Crawler", Areas.MacalaniaLake, 16000, 4000, 1, 4400, 25, 30, 100, 50, 30, 20, 0, 15, 4, 7000, true); // m122
        Add("Wendigo", Areas.MacalaniaLake, 18000, 1432, 32, 2000, 40, 0, 0, 0, 0, 18, 0, 15, 1, 3000, true); // m212

        // === MacalaniaTemple ===
        Add("Guado Guardian", Areas.MacalaniaTemple, 2000, 2000, 10, 290, 10, 15, 0, 0, 100, 12, 0, 15, 4, 300, true); // m141
        Add("Seymour", Areas.MacalaniaTemple, 6000, 1400, 100, 2000, 20, 25, 0, 25, 100, 20, 0, 15, 4, 5000, true); // m124
        Add("Anima", Areas.MacalaniaTemple, 18000, 1400, 50, 2500, 25, 20, 0, 0, 30, 25, 0, 20, 4, 3000, true); // m125
        Add("Dark Shiva", Areas.MacalaniaTemple, 1100000, 99999, 999, 20000, 173, 244, 163, 255, 250, 255, 0, 73, 5, 0, true); // m337

        // === Bikanel ===
        Add("Dingo", Areas.Bikanel, 125, 188, 10, 2, 13, 0, 0, 120, 0, 10, 5, 15, 1, 16, true); // m009
        Add("Zu", Areas.Bikanel, 12000, 12000, 50, 1200, 32, 30, 20, 20, 0, 8, 0, 15, 1, 1200, true); // m238
        Add("Sandragora", Areas.Bikanel, 12750, 1432, 3, 540, 25, 0, 0, 0, 0, 12, 0, 15, 1, 336, true); // m221
        Add("Dark Ifrit", Areas.Bikanel, 1400000, 99999, 999, 20000, 220, 177, 173, 163, 230, 124, 8, 27, 5, 0, true); // m335

        // === Airship ===
        Add("Cid", Areas.Airship, 410, 1, 1, 0, 1, 0, 0, 0, 0, 16, 0, 0, 4, 0, true); // m149
        Add("Evrae", Areas.Airship, 32000, 2000, 500, 5400, 36, 30, 0, 0, 100, 20, 0, 15, 4, 2600, true); // m119
        Add("Left Arm", Areas.Airship, 500000, 99999, 999, 10000, 200, 150, 200, 200, 255, 150, 120, 10, 6, 0, true); // m346
        Add("Right Arm", Areas.Airship, 500000, 99999, 999, 10000, 200, 150, 200, 200, 255, 150, 120, 10, 6, 0, true); // m345
        Add("Magic Urn", Areas.Airship, 999999, 999999, 9999, 0, 1, 1, 255, 255, 0, 0, 0, 0, 1, 0, true); // m255
        Add("Penance", Areas.Airship, 12000000, 99999, 999, 60000, 255, 255, 240, 200, 255, 255, 0, 10, 6, 0, true); // m344

        // === Bevelle ===
        Add("Gate Lock", Areas.Bevelle, 500, 2000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 4, 0, true); // m162
        Add("Gate Lock", Areas.Bevelle, 500, 2000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 5, 0, true); // m171
        Add("Mortibody", Areas.Bevelle, 4000, 36000, 50, 0, 22, 20, 50, 0, 100, 28, 0, 20, 4, 0, true); // m127
        Add("Evrae Altana", Areas.Bevelle, 16384, 2000, 200, 5800, 32, 27, 0, 0, 100, 25, 0, 15, 4, 3000, true); // m120
        Add("Seymour Natus", Areas.Bevelle, 36000, 3500, 200, 6300, 30, 25, 0, 0, 100, 21, 0, 15, 4, 3500, true); // m126
        Add("Magic Urn", Areas.Bevelle, 999999, 999999, 9999, 0, 1, 1, 255, 255, 0, 0, 0, 0, 1, 0, true); // m255

        // === BevelleTemple ===
        Add("Isaaru", Areas.BevelleTemple, 10, 10, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m248
        Add("Grothia (Ifrit)", Areas.BevelleTemple, 8000, 2550, 600, 0, 23, 21, 10, 0, 0, 18, 0, 15, 1, 0, true); // m284; kernel name "Fist"
        Add("Pterya (Valefor)", Areas.BevelleTemple, 12000, 2550, 1000, 0, 20, 18, 10, 10, 0, 21, 0, 15, 4, 0, true); // m254; kernel name "Wing"
        Add("Spathi (Bahamut)", Areas.BevelleTemple, 20000, 2550, 1500, 0, 31, 38, 0, 0, 0, 20, 0, 15, 1, 0, true); // m287; kernel name "Sword"

        // === CalmLands ===
        Add("Belgemine", Areas.CalmLands, 10, 10, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m250
        Add("Mira", Areas.CalmLands, 10, 10, 1, 0, 7, 0, 0, 0, 10, 0, 2, 15, 5, 0, true); // m249
        Add("Sinscale", Areas.CalmLands, 100, 300, 1, 0, 10, 0, 0, 0, 30, 0, 0, 0, 1, 0, true); // m116
        Add("Shiva", Areas.CalmLands, 15000, 1432, 900, 0, 20, 20, 180, 180, 0, 21, 0, 15, 1, 0, true); // m286
        Add("Yojimbo", Areas.CalmLands, 33000, 4060, 2000, 0, 34, 35, 80, 0, 0, 32, 0, 15, 1, 0, true); // m288
        Add("Defender X", Areas.CalmLands, 64000, 4060, 1, 6600, 42, 5, 30, 0, 0, 20, 0, 15, 1, 3500, true); // m229
        Add("Dark Yojimbo", Areas.CalmLands, 1600000, 99999, 999, 8000, 244, 131, 210, 144, 255, 243, 0, 114, 5, 0, true); // m340

        // === RemiemTemple ===
        Add("Belgemine", Areas.RemiemTemple, 10, 10, 1, 0, 1, 0, 0, 0, 0, 0, 0, 15, 5, 0, true); // m250
        Add("Ixion", Areas.RemiemTemple, 6000, 924, 450, 0, 22, 23, 0, 0, 0, 17, 0, 15, 1, 0, true); // m285
        Add("Ifrit (Belgemine)", Areas.RemiemTemple, 8000, 2550, 600, 0, 23, 21, 10, 0, 0, 18, 0, 15, 1, 0, true); // m284; kernel name "Fist"
        Add("Valefor (Belgemine)", Areas.RemiemTemple, 12000, 2550, 1000, 0, 20, 18, 10, 10, 0, 21, 0, 15, 4, 0, true); // m254; kernel name "Wing"
        Add("Shiva", Areas.RemiemTemple, 15000, 1432, 900, 0, 20, 20, 180, 180, 0, 21, 0, 15, 1, 0, true); // m286
        Add("Bahamut (Belgemine)", Areas.RemiemTemple, 20000, 2550, 1500, 0, 31, 38, 0, 0, 0, 20, 0, 15, 1, 0, true); // m287; kernel name "Sword"
        Add("Mindy", Areas.RemiemTemple, 20000, 20000, 7000, 0, 21, 28, 0, 0, 0, 20, 0, 15, 1, 0, true); // m291
        Add("Yojimbo", Areas.RemiemTemple, 33000, 4060, 2000, 0, 34, 35, 80, 0, 0, 32, 0, 15, 1, 0, true); // m288
        Add("Sandy", Areas.RemiemTemple, 35000, 35000, 3000, 0, 35, 18, 0, 0, 0, 24, 0, 15, 1, 0, true); // m289
        Add("Cindy", Areas.RemiemTemple, 48000, 48000, 8000, 0, 48, 38, 0, 0, 0, 15, 0, 15, 1, 0, true); // m290
        Add("Anima", Areas.RemiemTemple, 54000, 54000, 3000, 0, 38, 60, 0, 0, 0, 15, 0, 15, 1, 0, true); // m265

        // === MtGagazet ===
        Add("Mortiorchis", Areas.MtGagazet, 4000, 36000, 512, 0, 40, 40, 100, 0, 100, 38, 0, 15, 4, 0, true); // m143
        Add("Biran Ronso", Areas.MtGagazet, 9999, 2500, 200, 4500, 25, 30, 30, 10, 100, 32, 0, 15, 4, 1500, true); // m134
        Add("Yenke Ronso", Areas.MtGagazet, 9999, 2500, 200, 4500, 25, 30, 30, 10, 100, 32, 0, 15, 4, 1500, true); // m135
        Add("Sanctuary Keeper", Areas.MtGagazet, 40000, 6400, 256, 11000, 37, 40, 100, 100, 50, 32, 0, 15, 4, 6500, true); // m128
        Add("Seymour Flux", Areas.MtGagazet, 70000, 3500, 512, 10000, 30, 15, 40, 40, 100, 38, 0, 15, 4, 6000, true); // m142
        Add("Dark Anima", Areas.MtGagazet, 8000000, 99999, 999, 30000, 155, 255, 230, 255, 255, 183, 0, 85, 5, 0, true); // m339

        // === ZanarkandDome ===
        Add("Circle", Areas.ZanarkandDome, 10000, 10000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 4, 0, true); // m146
        Add("Spectral Keeper", Areas.ZanarkandDome, 52000, 8000, 500, 12000, 36, 0, 100, 100, 8, 36, 0, 15, 4, 7000, true); // m129
        Add("Yunalesca", Areas.ZanarkandDome, 132000, 10000, 500, 14000, 20, 30, 50, 50, 0, 40, 0, 20, 4, 9000, true); // m130
        Add("Dark Bahamut", Areas.ZanarkandDome, 4000000, 99999, 999, 30000, 245, 222, 234, 233, 250, 255, 0, 102, 5, 0, true); // m338

        // === SinBattle ===
        Add("Cid", Areas.SinBattle, 410, 1, 1, 0, 1, 0, 0, 0, 0, 16, 0, 0, 4, 0, true); // m149
        Add("Sinspawn Genais", Areas.SinBattle, 20000, 2000, 200, 1800, 30, 35, 80, 50, 0, 25, 0, 15, 4, 10000, true); // m139
        Add("Sin", Areas.SinBattle, 36000, 3000, 999, 18000, 1, 30, 100, 100, 0, 20, 0, 15, 4, 10000, true); // m138
        Add("Left Fin", Areas.SinBattle, 65000, 10000, 999, 16000, 30, 30, 100, 50, 0, 20, 0, 15, 4, 10000, true); // m136
        Add("Right Fin", Areas.SinBattle, 65000, 10000, 999, 17000, 30, 30, 100, 50, 0, 20, 0, 15, 4, 10000, true); // m137
        Add("Sin", Areas.SinBattle, 140000, 16000, 999, 20000, 30, 30, 40, 40, 0, 30, 0, 15, 4, 12000, true); // m140

        // === InsideSin ===
        Add("Sinscale", Areas.InsideSin, 100, 300, 1, 0, 10, 0, 0, 0, 30, 0, 0, 0, 1, 0, true); // m116
        Add("Possessed aeon", Areas.InsideSin, 168, 168, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, true); // m168; kernel name is a text placeholder: takes the name of your aeon
        Add("Possessed aeon", Areas.InsideSin, 169, 169, 1, 0, 7, 0, 0, 0, 10, 0, 2, 0, 3, 0, true); // m169; kernel name is a text placeholder: takes the name of your aeon
        Add("Possessed aeon", Areas.InsideSin, 1000, 1000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, true); // m163; kernel name is a text placeholder: takes the name of your aeon
        Add("Cindy", Areas.InsideSin, 2000, 2000, 1, 0, 1, 1, 1, 0, 0, 1, 1, 0, 4, 0, true); // m178
        Add("Mindy", Areas.InsideSin, 2000, 2000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 4, 0, true); // m180
        Add("Possessed aeon", Areas.InsideSin, 2000, 2000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, true); // m164; kernel name is a text placeholder: takes the name of your aeon
        Add("Sandy", Areas.InsideSin, 2000, 2000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 4, 0, true); // m179
        Add("Possessed aeon", Areas.InsideSin, 3000, 3000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, true); // m165; kernel name is a text placeholder: takes the name of your aeon
        Add("Possessed aeon", Areas.InsideSin, 4000, 4000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, true); // m166; kernel name is a text placeholder: takes the name of your aeon
        Add("Possessed aeon", Areas.InsideSin, 5000, 5000, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, true); // m167; kernel name is a text placeholder: takes the name of your aeon
        Add("Braska's Final Aeon", Areas.InsideSin, 60000, 20000, 100, 0, 45, 50, 100, 100, 10, 44, 0, 15, 6, 0, true); // m132
        Add("Yu Pagoda", Areas.InsideSin, 65535, 5000, 5000, 0, 1, 20, 0, 50, 0, 40, 0, 15, 5, 0, true); // m173, m174
        Add("Seymour Omnis", Areas.InsideSin, 80000, 15000, 999, 24000, 20, 35, 180, 100, 0, 40, 0, 20, 4, 12000, true); // m131
        Add("Yu Yevon", Areas.InsideSin, 99999, 99999, 1, 0, 1, 200, 0, 0, 0, 44, 0, 0, 5, 0, true); // m176
    }

    private static void InitializeRegularEnemies()
    {
        // Monsters met in battles you can escape, by area, then HP
        // Format: Name, Area, HP, OverkillHP, MP, AP, Str, Mag, Def, MDef, Acc, Agl, Eva, Luck, ZanmatoLv, Gil

        // === CidShip ===
        Add("Piranha", Areas.CidShip, 50, 225, 1, 1, 6, 0, 0, 0, 0, 12, 0, 15, 1, 2); // m068
        Add("Piranha", Areas.CidShip, 100, 225, 2, 1, 8, 0, 0, 0, 0, 9, 0, 15, 1, 3); // m069
        Add("Piranha", Areas.CidShip, 150, 225, 3, 1, 10, 0, 0, 0, 0, 6, 0, 15, 1, 5); // m070

        // === Besaid ===
        Add("Piranha", Areas.Besaid, 50, 225, 1, 1, 6, 0, 0, 0, 0, 12, 0, 15, 1, 2); // m068
        Add("Condor", Areas.Besaid, 95, 143, 15, 2, 9, 0, 0, 0, 0, 11, 10, 15, 1, 12); // m028
        Add("Piranha", Areas.Besaid, 100, 225, 2, 1, 8, 0, 0, 0, 0, 9, 0, 15, 1, 3); // m069
        Add("Dingo", Areas.Besaid, 125, 188, 10, 2, 13, 0, 0, 120, 0, 10, 5, 15, 1, 16); // m009, m231
        Add("Piranha", Areas.Besaid, 150, 225, 3, 1, 10, 0, 0, 0, 0, 6, 0, 15, 1, 5); // m070
        Add("Water Flan", Areas.Besaid, 315, 473, 30, 2, 3, 15, 120, 0, 0, 5, 0, 15, 1, 18); // m016
        Add("Garuda", Areas.Besaid, 4000, 560, 50, 170, 21, 40, 0, 0, 0, 14, 0, 15, 1, 140); // m044

        // === Kilika ===
        Add("Killer Bee", Areas.Kilika, 110, 165, 5, 9, 8, 0, 0, 0, 0, 8, 10, 15, 1, 23); // m031
        Add("Dinonix", Areas.Kilika, 140, 210, 25, 9, 14, 0, 0, 120, 0, 13, 5, 15, 1, 27); // m022
        Add("Yellow Element", Areas.Kilika, 300, 450, 100, 9, 1, 18, 120, 0, 0, 5, 0, 15, 1, 33); // m077
        Add("Ragora", Areas.Kilika, 780, 1170, 15, 20, 18, 0, 0, 0, 0, 8, 0, 15, 1, 48); // m039

        // === MiihenHighroad ===
        Add("Floating Eye", Areas.MiihenHighroad, 140, 210, 200, 21, 1, 18, 0, 120, 0, 10, 11, 15, 1, 44); // m035
        Add("Mi'ihen Fang", Areas.MiihenHighroad, 160, 240, 20, 20, 16, 0, 0, 120, 0, 13, 5, 15, 1, 33); // m010
        Add("Ipiria", Areas.MiihenHighroad, 180, 270, 35, 24, 15, 0, 0, 120, 0, 13, 7, 15, 1, 46); // m023
        Add("Raldo", Areas.MiihenHighroad, 240, 360, 10, 20, 19, 0, 0, 120, 0, 5, 0, 15, 1, 42); // m001, m235
        Add("Vouivre", Areas.MiihenHighroad, 255, 383, 22, 24, 20, 21, 0, 120, 0, 6, 0, 15, 1, 60); // m059
        Add("White Element", Areas.MiihenHighroad, 390, 585, 120, 20, 1, 22, 120, 0, 0, 5, 0, 15, 1, 48); // m078
        Add("Thunder Flan", Areas.MiihenHighroad, 450, 675, 50, 24, 1, 17, 120, 0, 0, 6, 0, 15, 1, 50); // m017
        Add("Bomb", Areas.MiihenHighroad, 850, 560, 30, 22, 19, 20, 0, 0, 0, 11, 0, 15, 1, 70); // m193
        Add("Dual Horn", Areas.MiihenHighroad, 1875, 560, 18, 42, 22, 3, 0, 0, 0, 12, 0, 15, 1, 105); // m055

        // === MushroomRock ===
        Add("Floating Eye", Areas.MushroomRock, 140, 210, 200, 21, 1, 18, 0, 120, 0, 10, 11, 15, 1, 44); // m035
        Add("Gandarewa", Areas.MushroomRock, 148, 220, 160, 32, 1, 23, 0, 120, 0, 9, 12, 15, 1, 62); // m006
        Add("Ipiria", Areas.MushroomRock, 180, 270, 35, 24, 15, 0, 0, 120, 0, 13, 7, 15, 1, 46); // m023
        Add("Bite Bug", Areas.MushroomRock, 200, 300, 10, 40, 13, 0, 0, 0, 0, 15, 12, 15, 1, 62); // m032
        Add("Raptor", Areas.MushroomRock, 200, 300, 45, 32, 18, 0, 0, 120, 0, 14, 7, 15, 1, 48); // m024
        Add("Simurgh", Areas.MushroomRock, 200, 300, 27, 48, 13, 0, 0, 0, 0, 17, 0, 15, 1, 73); // m029
        Add("Garm", Areas.MushroomRock, 240, 360, 35, 48, 17, 0, 0, 120, 0, 16, 7, 15, 1, 88); // m011
        Add("Vouivre", Areas.MushroomRock, 255, 383, 22, 24, 20, 21, 0, 120, 0, 6, 0, 15, 1, 60); // m059
        Add("Lamashtu", Areas.MushroomRock, 275, 413, 21, 32, 23, 20, 0, 120, 0, 6, 0, 15, 1, 72); // m060
        Add("Bunyip", Areas.MushroomRock, 400, 600, 15, 48, 22, 0, 0, 120, 0, 6, 0, 15, 1, 97); // m002
        Add("Red Element", Areas.MushroomRock, 450, 675, 130, 32, 1, 23, 120, 0, 0, 6, 0, 15, 1, 55); // m079
        Add("Thunder Flan", Areas.MushroomRock, 450, 675, 50, 24, 1, 17, 120, 0, 0, 6, 0, 15, 1, 50); // m017
        Add("Funguar", Areas.MushroomRock, 540, 810, 60, 44, 1, 26, 0, 0, 0, 4, 0, 15, 1, 42); // m214
        Add("Snow Flan", Areas.MushroomRock, 600, 900, 120, 48, 1, 19, 120, 0, 0, 7, 0, 15, 1, 93); // m018
        Add("Bomb", Areas.MushroomRock, 850, 560, 30, 22, 19, 20, 0, 0, 0, 11, 0, 15, 1, 70); // m193
        Add("Dual Horn", Areas.MushroomRock, 1875, 560, 18, 42, 22, 3, 0, 0, 0, 12, 0, 15, 1, 105); // m055
        Add("Basilisk", Areas.MushroomRock, 2025, 924, 20, 140, 14, 35, 0, 0, 0, 9, 0, 15, 1, 125); // m185
        Add("Garuda", Areas.MushroomRock, 4000, 560, 50, 170, 21, 40, 0, 0, 0, 14, 0, 15, 1, 140); // m044
        Add("Ochu", Areas.MushroomRock, 7200, 924, 35, 180, 22, 14, 0, 0, 0, 6, 0, 15, 1, 520); // m189

        // === Moonflow ===
        Add("Gandarewa", Areas.Moonflow, 148, 220, 160, 32, 1, 23, 0, 120, 0, 9, 12, 15, 1, 62); // m006
        Add("Bite Bug", Areas.Moonflow, 200, 300, 10, 40, 13, 0, 0, 0, 0, 15, 12, 15, 1, 62); // m032
        Add("Garm", Areas.Moonflow, 240, 360, 35, 48, 17, 0, 0, 120, 0, 16, 7, 15, 1, 88); // m011
        Add("Bunyip", Areas.Moonflow, 400, 600, 15, 48, 22, 0, 0, 120, 0, 6, 0, 15, 1, 97); // m002, m236
        Add("Funguar", Areas.Moonflow, 540, 810, 60, 44, 1, 26, 0, 0, 0, 4, 0, 15, 1, 42); // m214
        Add("Snow Flan", Areas.Moonflow, 600, 900, 120, 48, 1, 19, 120, 0, 0, 7, 0, 15, 1, 93); // m018
        Add("Ochu", Areas.Moonflow, 7200, 924, 35, 180, 22, 14, 0, 0, 0, 6, 0, 15, 1, 520); // m189

        // === ThunderPlains ===
        Add("Aerouge", Areas.ThunderPlains, 200, 300, 220, 92, 1, 16, 0, 120, 0, 11, 13, 15, 1, 144); // m007
        Add("Buer", Areas.ThunderPlains, 230, 345, 250, 92, 1, 22, 0, 120, 0, 12, 12, 15, 1, 132); // m036
        Add("Melusine", Areas.ThunderPlains, 265, 405, 65, 92, 20, 0, 0, 120, 0, 17, 8, 15, 1, 108); // m025
        Add("Kusariqqu", Areas.ThunderPlains, 445, 668, 31, 92, 32, 35, 0, 120, 0, 7, 0, 15, 1, 112); // m061
        Add("Qactuar", Areas.ThunderPlains, 500, 750, 1, 350, 19, 0, 0, 255, 0, 15, 17, 15, 2, 1500); // m207
        Add("Gold Element", Areas.ThunderPlains, 1200, 1800, 180, 92, 1, 32, 120, 0, 0, 7, 0, 15, 1, 107); // m080
        Add("Larva", Areas.ThunderPlains, 1498, 924, 1000, 262, 10, 19, 40, 45, 0, 10, 0, 15, 1, 330); // m209
        Add("Iron Giant", Areas.ThunderPlains, 3600, 924, 1, 800, 30, 0, 0, 0, 0, 7, 0, 15, 1, 600); // m181; name missing in the kernel

        // === MacalaniaForest ===
        Add("Wasp", Areas.MacalaniaForest, 360, 540, 30, 240, 17, 0, 0, 0, 0, 18, 13, 15, 1, 142); // m033
        Add("Iguion", Areas.MacalaniaForest, 370, 555, 70, 240, 23, 0, 0, 120, 0, 19, 8, 15, 1, 138); // m026
        Add("Murussu", Areas.MacalaniaForest, 580, 870, 20, 240, 25, 0, 0, 120, 0, 7, 0, 15, 1, 165); // m003
        Add("Blue Element", Areas.MacalaniaForest, 1500, 2250, 220, 240, 1, 27, 120, 0, 0, 9, 0, 15, 1, 180); // m081
        Add("Xiphos", Areas.MacalaniaForest, 2700, 1432, 5, 520, 20, 0, 0, 0, 0, 17, 0, 15, 1, 220); // m217
        Add("Chimera", Areas.MacalaniaForest, 5250, 1432, 130, 1220, 25, 22, 0, 0, 0, 9, 0, 15, 1, 970); // m087

        // === MacalaniaLake ===
        Add("Evil Eye", Areas.MacalaniaLake, 310, 465, 300, 300, 1, 26, 0, 120, 0, 15, 13, 15, 1, 205); // m037
        Add("Snow Wolf", Areas.MacalaniaLake, 400, 600, 50, 300, 20, 0, 0, 120, 0, 20, 8, 15, 1, 192); // m012
        Add("Mafdet", Areas.MacalaniaLake, 710, 1065, 25, 300, 29, 0, 0, 120, 0, 9, 0, 15, 1, 172); // m004
        Add("Guado Guardian", Areas.MacalaniaLake, 1200, 1432, 330, 290, 1, 14, 0, 0, 0, 20, 0, 15, 1, 480); // m213
        Add("Ice Flan", Areas.MacalaniaLake, 1350, 2025, 160, 300, 1, 21, 120, 0, 0, 9, 0, 15, 1, 188); // m019

        // === MacalaniaTemple ===
        Add("Evil Eye", Areas.MacalaniaTemple, 310, 465, 300, 300, 1, 26, 0, 120, 0, 15, 13, 15, 1, 205); // m037
        Add("Snow Wolf", Areas.MacalaniaTemple, 400, 600, 50, 300, 20, 0, 0, 120, 0, 20, 8, 15, 1, 192); // m012
        Add("Mafdet", Areas.MacalaniaTemple, 710, 1065, 25, 300, 29, 0, 0, 120, 0, 9, 0, 15, 1, 172); // m004
        Add("Guado Guardian", Areas.MacalaniaTemple, 1200, 1432, 330, 290, 1, 14, 0, 0, 0, 20, 0, 15, 1, 480); // m213
        Add("Ice Flan", Areas.MacalaniaTemple, 1350, 2025, 160, 300, 1, 21, 120, 0, 0, 9, 0, 15, 1, 188); // m019

        // === Bikanel ===
        Add("Alcyone", Areas.Bikanel, 430, 645, 42, 310, 16, 0, 0, 0, 0, 26, 15, 15, 1, 240); // m030
        Add("Sand Wolf", Areas.Bikanel, 450, 675, 55, 310, 23, 0, 0, 120, 0, 23, 9, 15, 1, 225); // m013
        Add("Mushussu", Areas.Bikanel, 680, 1020, 38, 310, 36, 42, 0, 120, 0, 9, 0, 15, 1, 270); // m062
        Add("Cactuar", Areas.Bikanel, 800, 1200, 1, 8000, 23, 0, 0, 255, 0, 24, 20, 15, 2, 1500); // m208
        Add("Mech Guard", Areas.Bikanel, 1280, 1432, 1, 310, 25, 0, 0, 0, 0, 10, 0, 15, 1, 600); // m091
        Add("Mech Gunner", Areas.Bikanel, 2800, 1432, 1, 540, 31, 0, 10, 10, 0, 6, 0, 15, 1, 800); // m096
        Add("Zu", Areas.Bikanel, 18000, 1432, 50, 1200, 37, 35, 20, 20, 0, 20, 0, 15, 1, 1200); // m045
        Add("Sand Worm", Areas.Bikanel, 45000, 1432, 100, 2000, 30, 28, 5, 5, 0, 8, 0, 15, 1, 1000); // m046

        // === AlBhedHome ===
        Add("Evil Eye", Areas.AlBhedHome, 430, 645, 310, 480, 1, 25, 0, 120, 0, 17, 13, 15, 1, 280); // m225
        Add("Bomb", Areas.AlBhedHome, 2200, 1432, 45, 620, 20, 17, 0, 0, 0, 11, 0, 15, 1, 470); // m226
        Add("Guado Guardian", Areas.AlBhedHome, 2600, 1432, 600, 540, 1, 24, 0, 0, 0, 20, 0, 15, 1, 380); // m222
        Add("Dual Horn", Areas.AlBhedHome, 3795, 1432, 22, 820, 27, 8, 0, 0, 0, 17, 0, 15, 1, 520); // m228
        Add("Chimera", Areas.AlBhedHome, 9000, 1432, 200, 2000, 30, 25, 0, 0, 0, 10, 0, 15, 1, 980); // m227

        // === Airship ===
        Add("Evil Eye", Areas.Airship, 430, 645, 310, 480, 1, 25, 0, 120, 0, 17, 13, 15, 1, 280); // m225
        Add("Bomb", Areas.Airship, 2200, 1432, 45, 620, 20, 17, 0, 0, 0, 11, 0, 15, 1, 470); // m226
        Add("Dual Horn", Areas.Airship, 3795, 1432, 22, 820, 27, 8, 0, 0, 0, 17, 0, 15, 1, 520); // m228

        // === Bevelle ===
        Add("Sahagin", Areas.Bevelle, 380, 570, 20, 560, 13, 0, 0, 0, 0, 18, 0, 15, 1, 200); // m042
        Add("Warrior Monk", Areas.Bevelle, 1400, 2100, 20, 420, 20, 20, 0, 0, 0, 17, 0, 15, 1, 460); // m199
        Add("Phlegyas", Areas.Bevelle, 1680, 2108, 50, 650, 26, 33, 0, 20, 0, 12, 0, 15, 1, 410); // m051
        Add("YAT-99", Areas.Bevelle, 2700, 2108, 1, 1870, 40, 32, 0, 120, 0, 9, 0, 15, 1, 1300); // m191
        Add("Remora", Areas.Bevelle, 3000, 2108, 22, 830, 30, 25, 30, 0, 0, 11, 0, 15, 1, 535); // m053
        Add("YKT-63", Areas.Bevelle, 4200, 2108, 1, 1870, 30, 0, 0, 60, 0, 22, 0, 15, 1, 1300); // m195
        Add("Octopus", Areas.Bevelle, 4500, 2108, 1, 700, 27, 5, 0, 0, 0, 10, 0, 15, 1, 220); // m058

        // === BevelleTemple ===
        Add("Bat Eye", Areas.BevelleTemple, 380, 570, 280, 240, 1, 29, 0, 120, 0, 16, 13, 15, 1, 320); // m247
        Add("Cave Iguion", Areas.BevelleTemple, 550, 825, 1, 240, 24, 0, 0, 120, 0, 21, 9, 15, 1, 300); // m245
        Add("Swamp Mafdet", Areas.BevelleTemple, 850, 1275, 1, 240, 30, 0, 0, 120, 0, 6, 0, 15, 1, 290); // m246
        Add("Sahagin", Areas.BevelleTemple, 1380, 2070, 20, 200, 28, 24, 15, 0, 0, 15, 0, 15, 1, 180); // m043
        Add("Warrior Monk", Areas.BevelleTemple, 1400, 2100, 20, 420, 20, 20, 0, 0, 0, 19, 0, 15, 1, 460); // m197
        Add("Warrior Monk", Areas.BevelleTemple, 1400, 2100, 20, 420, 20, 20, 0, 0, 0, 17, 0, 15, 1, 460); // m199
        Add("Aqua Flan", Areas.BevelleTemple, 2025, 3038, 1, 240, 1, 22, 100, 0, 0, 9, 0, 15, 1, 340); // m241
        Add("Maze Larva", Areas.BevelleTemple, 2222, 2108, 1111, 1850, 11, 24, 40, 45, 0, 14, 0, 15, 1, 620); // m243
        Add("YAT-99", Areas.BevelleTemple, 2700, 2108, 1, 1870, 40, 32, 0, 120, 0, 9, 0, 15, 1, 1300); // m191
        Add("YKT-63", Areas.BevelleTemple, 4200, 2108, 1, 1870, 30, 0, 0, 60, 0, 22, 0, 15, 1, 1300); // m195

        // === CalmLands ===
        Add("Nebiros", Areas.CalmLands, 700, 1050, 65, 480, 22, 0, 0, 0, 0, 22, 16, 15, 1, 320); // m034
        Add("Imp", Areas.CalmLands, 880, 1320, 300, 770, 1, 25, 0, 180, 0, 24, 16, 15, 1, 610); // m008
        Add("Yowie", Areas.CalmLands, 900, 1350, 95, 810, 26, 0, 0, 180, 0, 29, 10, 15, 1, 480); // m027
        Add("Skoll", Areas.CalmLands, 1000, 1500, 60, 480, 28, 0, 0, 180, 0, 28, 10, 15, 1, 420); // m014
        Add("Flame Flan", Areas.CalmLands, 1500, 2250, 200, 480, 1, 20, 180, 0, 0, 6, 0, 15, 1, 448); // m020
        Add("Dark Element", Areas.CalmLands, 1800, 2700, 280, 810, 1, 30, 190, 0, 0, 11, 0, 15, 1, 520); // m082
        Add("Shred", Areas.CalmLands, 1950, 2925, 30, 480, 35, 0, 0, 180, 0, 10, 0, 15, 1, 368); // m005
        Add("Nidhogg", Areas.CalmLands, 2000, 3000, 46, 810, 43, 50, 0, 180, 0, 10, 0, 15, 1, 602); // m063
        Add("Mech Scouter", Areas.CalmLands, 2750, 4125, 1, 480, 30, 0, 0, 0, 0, 14, 0, 15, 1, 384); // m092
        Add("Mech Scouter", Areas.CalmLands, 2750, 4125, 1, 530, 30, 0, 0, 0, 0, 14, 0, 15, 1, 215); // m093
        Add("Thorn", Areas.CalmLands, 4080, 4060, 120, 830, 1, 25, 0, 0, 0, 8, 0, 15, 1, 530); // m215
        Add("Mech Hunter", Areas.CalmLands, 5500, 4060, 1, 820, 36, 0, 10, 10, 0, 8, 0, 15, 1, 673); // m097
        Add("Anacondaur", Areas.CalmLands, 5800, 4060, 70, 1380, 27, 48, 0, 0, 0, 16, 0, 15, 1, 750); // m186
        Add("Coeurl", Areas.CalmLands, 6000, 4060, 480, 1300, 38, 26, 0, 40, 0, 18, 0, 15, 1, 1100); // m089
        Add("Epaaj", Areas.CalmLands, 8700, 4060, 25, 970, 28, 0, 20, 20, 0, 28, 0, 15, 1, 950); // m084
        Add("Valaha", Areas.CalmLands, 8700, 4060, 29, 1320, 36, 21, 0, 0, 0, 23, 0, 15, 1, 720); // m056
        Add("Ogre", Areas.CalmLands, 9400, 4060, 3, 1080, 28, 0, 0, 0, 0, 17, 0, 15, 1, 980); // m066
        Add("Chimera Brain", Areas.CalmLands, 9800, 4060, 250, 1200, 34, 32, 10, 10, 0, 14, 0, 15, 1, 1000); // m088
        Add("Ghost", Areas.CalmLands, 9999, 4060, 350, 1450, 1, 33, 120, 0, 0, 14, 0, 15, 1, 810); // m050
        Add("Defender", Areas.CalmLands, 12000, 4060, 1, 2700, 40, 5, 0, 0, 0, 11, 0, 15, 1, 1300); // m048
        Add("Tonberry", Areas.CalmLands, 13500, 4060, 1, 6500, 40, 43, 10, 10, 0, 14, 0, 15, 1, 2000); // m223
        Add("Malboro", Areas.CalmLands, 27000, 4060, 1, 2200, 32, 32, 0, 0, 0, 10, 0, 15, 2, 1500); // m064
        Add("Magic Urn", Areas.CalmLands, 999999, 999999, 9999, 0, 1, 40, 255, 255, 0, 0, 0, 0, 1, 0); // m202
        Add("Magic Urn", Areas.CalmLands, 999999, 999999, 9999, 0, 1, 1, 255, 255, 0, 0, 0, 0, 1, 0); // m255

        // === MtGagazet ===
        Add("Splasher", Areas.MtGagazet, 200, 900, 2, 140, 14, 0, 0, 0, 0, 20, 10, 15, 1, 100); // m071
        Add("Splasher", Areas.MtGagazet, 400, 900, 4, 300, 19, 0, 0, 0, 0, 17, 8, 15, 1, 140); // m072
        Add("Splasher", Areas.MtGagazet, 600, 900, 6, 440, 24, 0, 0, 0, 0, 15, 6, 15, 1, 200); // m073
        Add("Imp", Areas.MtGagazet, 880, 1320, 300, 770, 1, 25, 0, 180, 0, 24, 16, 15, 1, 610); // m008
        Add("Bandersnatch", Areas.MtGagazet, 1800, 2700, 75, 820, 32, 0, 0, 180, 0, 32, 11, 15, 1, 880); // m015
        Add("Nidhogg", Areas.MtGagazet, 2000, 3000, 46, 810, 43, 50, 0, 180, 0, 10, 0, 15, 1, 602); // m063
        Add("Ahriman", Areas.MtGagazet, 2800, 4200, 400, 2200, 1, 38, 0, 180, 0, 24, 18, 15, 1, 650); // m038
        Add("Mech Leader", Areas.MtGagazet, 3700, 5550, 1, 830, 31, 28, 5, 5, 0, 19, 0, 15, 1, 530); // m094
        Add("Grat", Areas.MtGagazet, 4000, 6000, 25, 980, 28, 0, 50, 50, 0, 12, 0, 15, 1, 520); // m040
        Add("Achelous", Areas.MtGagazet, 5100, 7500, 85, 730, 33, 52, 10, 20, 0, 20, 0, 15, 1, 420); // m052
        Add("Grenade", Areas.MtGagazet, 7500, 5384, 63, 1350, 26, 24, 0, 150, 0, 17, 0, 15, 1, 540); // m194
        Add("Mech Defender", Areas.MtGagazet, 8700, 5384, 1, 950, 40, 0, 15, 10, 0, 7, 0, 15, 1, 880); // m098
        Add("Grendel", Areas.MtGagazet, 9500, 6972, 62, 2600, 41, 23, 50, 0, 0, 31, 0, 15, 1, 730); // m057
        Add("Maelspike", Areas.MtGagazet, 10000, 7500, 35, 600, 40, 33, 50, 0, 0, 14, 0, 15, 1, 330); // m054
        Add("Dark Flan", Areas.MtGagazet, 12800, 19200, 250, 3750, 1, 30, 220, 200, 0, 11, 0, 15, 1, 1080); // m021
        Add("Bashura", Areas.MtGagazet, 17000, 6972, 5, 1860, 34, 0, 45, 0, 0, 16, 0, 15, 1, 730); // m067
        Add("Behemoth", Areas.MtGagazet, 23000, 6972, 480, 6540, 43, 37, 0, 0, 0, 23, 0, 15, 2, 1350); // m085
        Add("Mandragora", Areas.MtGagazet, 31000, 5384, 120, 6230, 34, 40, 12, 15, 0, 13, 0, 15, 1, 1200); // m190

        // === ZanarkandRuins ===
        Add("Ahriman", Areas.ZanarkandRuins, 2800, 4200, 400, 2200, 1, 38, 0, 180, 0, 24, 18, 15, 1, 650); // m038
        Add("Grendel", Areas.ZanarkandRuins, 9500, 6972, 62, 2600, 41, 23, 50, 0, 0, 31, 0, 15, 1, 730); // m057
        Add("Dark Flan", Areas.ZanarkandRuins, 12800, 19200, 250, 3750, 1, 30, 220, 200, 0, 11, 0, 15, 1, 1080); // m021
        Add("Bashura", Areas.ZanarkandRuins, 17000, 6972, 5, 1860, 34, 0, 45, 0, 0, 16, 0, 15, 1, 730); // m067
        Add("Behemoth", Areas.ZanarkandRuins, 23000, 6972, 480, 6540, 43, 37, 0, 0, 0, 23, 0, 15, 2, 1350); // m085
        Add("Mandragora", Areas.ZanarkandRuins, 31000, 5384, 120, 6230, 34, 40, 12, 15, 0, 13, 0, 15, 1, 1200); // m190

        // === ZanarkandDome ===
        Add("Fallen Monk", Areas.ZanarkandDome, 3300, 4950, 1, 1200, 28, 33, 40, 40, 0, 27, 0, 15, 1, 540); // m198
        Add("Fallen Monk", Areas.ZanarkandDome, 3300, 4950, 1, 1200, 28, 33, 40, 40, 0, 22, 0, 15, 1, 540); // m200
        Add("YAT-97", Areas.ZanarkandDome, 3700, 5550, 1, 3200, 43, 38, 0, 120, 0, 12, 0, 15, 1, 1080); // m192
        Add("YKT-11", Areas.ZanarkandDome, 6200, 8848, 1, 3200, 34, 0, 0, 60, 0, 25, 0, 15, 1, 1080); // m196
        Add("Defender Z", Areas.ZanarkandDome, 42300, 8848, 1, 6000, 45, 5, 70, 70, 0, 16, 0, 15, 1, 2400); // m049

        // === InsideSin ===
        Add("Ahriman", Areas.InsideSin, 2800, 4200, 400, 2200, 1, 38, 0, 180, 0, 24, 18, 15, 1, 650); // m038
        Add("Exoray", Areas.InsideSin, 7400, 11100, 300, 2400, 1, 24, 0, 0, 0, 14, 0, 15, 1, 840); // m216
        Add("Wraith", Areas.InsideSin, 22222, 13560, 3500, 3100, 1, 24, 150, 50, 0, 25, 0, 15, 1, 1070); // m220
        Add("Gemini", Areas.InsideSin, 36000, 13560, 1, 7800, 33, 0, 50, 30, 9, 21, 1, 0, 1, 1111); // m182
        Add("Gemini", Areas.InsideSin, 36000, 13560, 1, 7800, 33, 0, 50, 30, 0, 21, 0, 15, 1, 1111); // m184
        Add("Demonolith", Areas.InsideSin, 45000, 13560, 9999, 11000, 33, 99, 0, 0, 0, 18, 0, 15, 1, 1470); // m095
        Add("Adamantoise", Areas.InsideSin, 54400, 11036, 40, 12500, 38, 31, 90, 90, 0, 15, 0, 15, 3, 2200); // m187
        Add("Varuna", Areas.InsideSin, 56000, 11036, 1, 19500, 13, 38, 70, 40, 0, 26, 0, 15, 1, 1780); // m188
        Add("Great Malboro", Areas.InsideSin, 64000, 13560, 1, 21000, 36, 42, 0, 0, 0, 18, 0, 15, 2, 1900); // m065
        Add("Behemoth King", Areas.InsideSin, 67500, 13560, 700, 16800, 46, 44, 25, 25, 0, 27, 0, 15, 2, 1850); // m086
        Add("Land Worm", Areas.InsideSin, 80000, 13560, 160, 22000, 55, 50, 10, 10, 0, 21, 0, 15, 1, 2200); // m047
        Add("Barbatos", Areas.InsideSin, 95000, 13560, 480, 17500, 42, 38, 100, 60, 0, 28, 0, 15, 2, 1550); // m210

        // === OmegaRuins ===
        Add("Floating Death", Areas.OmegaRuins, 6700, 10050, 520, 7100, 1, 47, 10, 150, 0, 33, 18, 15, 1, 1265); // m242
        Add("Black Element", Areas.OmegaRuins, 7600, 11400, 500, 3150, 1, 33, 250, 30, 0, 20, 0, 15, 1, 1040); // m083
        Add("Zaurus", Areas.OmegaRuins, 7850, 11775, 1, 5000, 38, 0, 50, 150, 0, 46, 14, 15, 1, 950); // m239
        Add("Spirit", Areas.OmegaRuins, 10000, 13560, 700, 4300, 1, 42, 90, 30, 0, 24, 0, 15, 1, 1300); // m219
        Add("Halma", Areas.OmegaRuins, 13000, 13560, 1, 5300, 46, 0, 30, 150, 0, 23, 0, 15, 1, 1030); // m240
        Add("Master Coeurl", Areas.OmegaRuins, 13000, 13560, 540, 6500, 42, 38, 50, 50, 0, 28, 0, 15, 1, 2030); // m090
        Add("Machea", Areas.OmegaRuins, 18000, 13560, 59, 8300, 40, 0, 70, 30, 0, 39, 0, 15, 1, 1450); // m244
        Add("Puroboros", Areas.OmegaRuins, 20000, 13560, 180, 3200, 40, 32, 60, 20, 0, 28, 0, 15, 1, 970); // m218
        Add("Wraith", Areas.OmegaRuins, 22222, 13560, 3500, 3100, 1, 24, 150, 50, 0, 25, 0, 15, 1, 1070); // m220
        Add("Gemini", Areas.OmegaRuins, 36000, 13560, 1, 7800, 33, 0, 50, 30, 9, 21, 1, 0, 1, 1111); // m182
        Add("Gemini", Areas.OmegaRuins, 36000, 13560, 1, 7800, 33, 0, 50, 30, 0, 21, 0, 15, 1, 1111); // m184
        Add("Mimic", Areas.OmegaRuins, 40000, 13560, 10, 0, 33, 38, 150, 150, 0, 29, 0, 15, 1, 50000); // m252
        Add("Mimic", Areas.OmegaRuins, 40000, 13560, 10, 0, 42, 12, 255, 0, 0, 22, 0, 15, 1, 50000); // m253
        Add("Mimic", Areas.OmegaRuins, 40000, 13560, 10, 0, 42, 58, 0, 255, 0, 22, 0, 15, 1, 50000); // m256
        Add("Defender Z", Areas.OmegaRuins, 42300, 8848, 1, 6000, 45, 5, 70, 70, 0, 16, 0, 15, 1, 2400); // m049
        Add("Demonolith", Areas.OmegaRuins, 45000, 13560, 9999, 11000, 33, 99, 0, 0, 0, 18, 0, 15, 1, 1470); // m095
        Add("Master Tonberry", Areas.OmegaRuins, 48000, 13560, 1, 20000, 47, 52, 40, 40, 0, 21, 0, 15, 1, 2400); // m224
        Add("Adamantoise", Areas.OmegaRuins, 54400, 11036, 40, 12500, 38, 31, 90, 90, 0, 15, 0, 15, 3, 2200); // m187
        Add("Varuna", Areas.OmegaRuins, 56000, 11036, 1, 19500, 13, 38, 70, 40, 0, 26, 0, 15, 1, 1780); // m188
        Add("Mimic", Areas.OmegaRuins, 60000, 13560, 10, 0, 54, 26, 0, 0, 0, 25, 0, 15, 1, 50000); // m251
        Add("Great Malboro", Areas.OmegaRuins, 64000, 13560, 1, 21000, 36, 42, 0, 0, 0, 18, 0, 15, 2, 1900); // m065
        Add("Ultima Weapon", Areas.OmegaRuins, 99999, 13560, 99, 40000, 50, 45, 60, 60, 0, 32, 0, 15, 4, 20000); // m099
        Add("Omega Weapon", Areas.OmegaRuins, 999999, 66666, 999, 50000, 64, 57, 90, 80, 0, 38, 0, 15, 4, 30000); // m100
    }
}
