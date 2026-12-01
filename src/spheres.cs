using System;
using System.Collections.Generic;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// Which spheres the player can get, and what the Clear Sphere does.
//  - Attribute, Master, Friend, Teleport and Warp Spheres are out of the game: wherever one would be given, a Clear Sphere is given.
//  - Special, Skill, Wht Magic and Blk Magic Spheres: at most 6 of each in a playthrough; past that an Ability Sphere is given.
//  - The Clear Sphere undoes a stat sphere: it only works on a node that a Strength, Defense, ... HP, MP or Luck Sphere
//    filled, anywhere on the grid; the node becomes empty again and that sphere goes back to the inventory.
public unsafe partial class MyModule
{
    private static readonly HashSet<ushort> RemovedSpheres =
    [
        ItemId.ITEM_ATTRIBUTE_SPHERE, ItemId.ITEM_MASTER_SPHERE,
        ItemId.ITEM_FRIEND_SPHERE, ItemId.ITEM_TELEPORT_SPHERE, ItemId.ITEM_WARP_SPHERE,
    ];
    private const ushort RemovedSphereReplacement = ItemId.ITEM_CLEAR_SPHERE;

    private const int    LimitedSphereMax         = 6;
    private const ushort LimitedSphereReplacement = ItemId.ITEM_ABILITY_SPHERE;

    // The limited spheres -> how many the player has obtained in this playthrough.
    // Kept with each save game through Fahrenheit's local state (gridreset.cs).
    private static readonly Dictionary<ushort, int> limitedSpheresObtained = new()
    {
        [ItemId.ITEM_SPECIAL_SPHERE]   = 0,
        [ItemId.ITEM_SKILL_SPHERE]     = 0,
        [ItemId.ITEM_WHT_MAGIC_SPHERE] = 0,
        [ItemId.ITEM_BLK_MAGIC_SPHERE] = 0,
    };

    // Sphere.special_role of the Clear Sphere (sphere.bin entry 28, item 0x205F).
    private const int ClearSphereRole = 23;

    // What a node made by a stat sphere gives: one of these, never an ability.
    private const SphereTargets StatTargets =
          SphereTargets.STRENGTH | SphereTargets.DEFENSE | SphereTargets.MAGIC   | SphereTargets.MAGIC_DEFENSE
        | SphereTargets.AGILITY  | SphereTargets.LUCK    | SphereTargets.EVASION | SphereTargets.ACCURACY
        | SphereTargets.HP       | SphereTargets.MP;

    // The nodes a stat sphere filled: node -> the item used. Recorded when it happens: nothing in a save says how a
    // node got its type, and comparing with the mod's grid file is wrong for any save started with another version of it.
    // Kept with each save game through Fahrenheit's local state (gridreset.cs).
    private static readonly Dictionary<ushort, ushort> statSphereNodes = new();

    // ---- what the player can get --------------------------------------------------------------------------------

    // What the game gives in place of this item.
    private static ushort allowedItem(ushort item)
    {
        if (RemovedSpheres.Contains(item)) return RemovedSphereReplacement;
        if (limitedSpheresObtained.TryGetValue(item, out int obtained) && obtained >= LimitedSphereMax) return LimitedSphereReplacement;
        return item;
    }

    // Every item the player receives or uses up goes through here: battle spoils, chests, events, shops.
    // Static, so that giveBackItem (static too) can name it to call the chain past it.
    public static int h_MsSaveItemUse(uint item_id, int amount)
    {
        if (amount > 0)
        {
            ushort item = allowedItem((ushort)item_id);
            if (limitedSpheresObtained.TryGetValue(item, out int obtained))
            {
                amount = Math.Min(amount, LimitedSphereMax - obtained); // at least 1: allowedItem kept the item
                limitedSpheresObtained[item] = obtained + amount;
            }
            item_id = item;
        }
        return FhCall.MsSaveItemUse.chain_from(h_MsSaveItemUse).fnptr!(item_id, amount);
    }

    // Puts an item back in the inventory. A sphere given back is not a new one: it skips the rules above.
    private static void giveBackItem(ushort item, int amount)
        => FhCall.MsSaveItemUse.chain_from(h_MsSaveItemUse).fnptr!(item, amount);

    // The spoils screen reads the monster's loot, so the loot itself shows what the player will really get.
    private static void filterMonsterLoot(Chr* mon)
    {
        ChrLoot* loot = mon->loot;
        if (loot == null) return;

        filterItemLoot(&loot->item_loot);
        filterItemLoot(&loot->item_loot_overkill);
        loot->steal_loot.item_common = allowedItem(loot->steal_loot.item_common);
        loot->steal_loot.item_rare   = allowedItem(loot->steal_loot.item_rare);
        loot->steal_loot.item_bribe  = allowedItem(loot->steal_loot.item_bribe);

        filterGearLoot(&loot->equipment_loot); // abilities.cs
    }

    private static void filterItemLoot(ChrItemLoot* loot)
    {
        loot->item_primary_common   = allowedItem(loot->item_primary_common);
        loot->item_primary_rare     = allowedItem(loot->item_primary_rare);
        loot->item_secondary_common = allowedItem(loot->item_secondary_common);
        loot->item_secondary_rare   = allowedItem(loot->item_secondary_rare);
    }

    // ---- Clear Sphere -------------------------------------------------------------------------------------------

    // The stat sphere that filled this node, or 0.
    private static ushort statSphereUsedOn(int node_idx) => statSphereNodes.GetValueOrDefault((ushort)node_idx);

    // The sphere being used on the grid, while the game applies it (set by h_AbmapUseItem); 0 otherwise.
    private static int sphereInUse;

    // Called from the ChangeNode hook, when a sphere gives a node a new type. The game only stores the change there
    // and writes the node some 20 frames later, after the animation: the node itself cannot be read back at once.
    // A key or a Clear Sphere leaves an empty node, a stat sphere a node that gives a stat: the second kind is
    // recorded, the first kind ends any record of the node.
    private static void recordNodeChange(int node_idx, int new_type)
    {
        if (sphereInUse == 0) return;

        bool gives_stat = gridDataLayoutOk()
            && (excelEntry<SphereGridNodeType>(NodeTypeTable, new_type)->sphere_effect & StatTargets) != 0;

        if (gives_stat) statSphereNodes[(ushort)node_idx] = (ushort)sphereInUse;
        else            statSphereNodes.Remove((ushort)node_idx);
        logger.Info($"Node {node_idx} becomes type {new_type} with item 0x{sphereInUse:X4}: {(gives_stat ? "recorded as filled by a stat sphere" : "no longer recorded")}");
    }

    // The game lists the targets of a sphere among the nodes next to the character, or on the whole grid when the
    // sphere's range is UNLIMITED. The Clear Sphere reaches the whole grid. Set in the table the game has loaded,
    // so it holds for every language; called every frame because the game can load its tables again.
    private static void clearSphereReachesWholeGrid()
    {
        byte* spheres = excelTable(SphereTable);
        if (spheres == null || sizeof(Sphere) != *(ushort*)(spheres + ExcelEntrySize)) return;

        Sphere* sphere = (Sphere*)(spheres + *(uint*)(spheres + ExcelDataOffset));
        for (int idx = *(ushort*)(spheres + ExcelFirstIdx); idx <= *(ushort*)(spheres + ExcelLastIdx); idx++, sphere++)
        {
            if (sphere->special_role == ClearSphereRole) sphere->range = SphereRange.UNLIMITED;
        }
    }

    // The game asks this for every node when it shows where a sphere can go, and again when the sphere is used.
    // Only a node a stat sphere filled is a target for the Clear Sphere. A lock never is; a lock that was opened
    // and then filled with a stat sphere is, and it stays open.
    public int h_AbmapCanUseSphere(int special_role, int node_idx, SphereGridNodeType* node_type, int chr_id)
    {
        int usable = AbmapCanUseSphere.chain_from(h_AbmapCanUseSphere).fnptr!(special_role, node_idx, node_type, chr_id);
        if (special_role == ClearSphereRole && usable != 0 && statSphereUsedOn(node_idx) == 0) return 0;
        return usable;
    }

    // ---- debug --------------------------------------------------------------------------------------------------

    // Every loaded save gets one more of each sphere the mod allows, to test the rules above. The limited ones
    // do not count towards their limit. Must be false in a release.
    private const bool DebugGiveSpheres = true;

    private static void debugGiveSpheres()
    {
        if (!gridDataLayoutOk()) return;

        byte* items = excelTable(ItemTable);
        int   last  = *(ushort*)(items + ExcelLastIdx);
        for (int idx = *(ushort*)(items + ExcelFirstIdx); idx <= last; idx++)
        {
            ushort item = (ushort)(ItemIdBase + idx);
            if (excelEntry<PCommand>(ItemTable, idx)->command_pdata.sphere_grid_role == NoSphere || RemovedSpheres.Contains(item)) continue;
            giveBackItem(item, 1);
        }
        logger.Info("Debug: one of each sphere added to the inventory");
    }
}
