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
//    filled; the node becomes empty again and that sphere goes back to the inventory.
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

    // The stat a node gives -> the sphere that puts that stat on an empty node. The game has this link only in code
    // (the switch of AbmapUseSphere turns each of these spheres into a node type), not in a table.
    private static readonly Dictionary<SphereTargets, ushort> StatSphereItems = new()
    {
        [SphereTargets.STRENGTH]      = ItemId.ITEM_STRENGTH_SPHERE,
        [SphereTargets.DEFENSE]       = ItemId.ITEM_DEFENSE_SPHERE,
        [SphereTargets.MAGIC]         = ItemId.ITEM_MAGIC_SPHERE,
        [SphereTargets.MAGIC_DEFENSE] = ItemId.ITEM_MAGIC_DEF_SPHERE,
        [SphereTargets.AGILITY]       = ItemId.ITEM_AGILITY_SPHERE,
        [SphereTargets.EVASION]       = ItemId.ITEM_EVASION_SPHERE,
        [SphereTargets.ACCURACY]      = ItemId.ITEM_ACCURACY_SPHERE,
        [SphereTargets.LUCK]          = ItemId.ITEM_LUCK_SPHERE,
        [SphereTargets.HP]            = ItemId.ITEM_HP_SPHERE,
        [SphereTargets.MP]            = ItemId.ITEM_MP_SPHERE,
    };

    // ---- what the player can get --------------------------------------------------------------------------------

    // What the game gives in place of this item.
    private static ushort allowedItem(ushort item)
    {
        if (RemovedSpheres.Contains(item)) return RemovedSphereReplacement;
        if (limitedSpheresObtained.TryGetValue(item, out int obtained) && obtained >= LimitedSphereMax) return LimitedSphereReplacement;
        return item;
    }

    // Every item the player receives or uses up goes through here: battle spoils, chests, events, shops.
    public int h_MsSaveItemUse(uint item_id, int amount)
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
        return FhCall.MsSaveItemUse.chain_from(hook_MsSaveItemUse).fnptr!(item_id, amount);
    }

    // Puts an item back in the inventory. A sphere given back is not a new one: it skips the rules above.
    private static void giveBackItem(ushort item, int amount)
        => FhCall.MsSaveItemUse.chain_from(hook_MsSaveItemUse).fnptr!(item, amount);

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
    }

    private static void filterItemLoot(ChrItemLoot* loot)
    {
        loot->item_primary_common   = allowedItem(loot->item_primary_common);
        loot->item_primary_rare     = allowedItem(loot->item_primary_rare);
        loot->item_secondary_common = allowedItem(loot->item_secondary_common);
        loot->item_secondary_rare   = allowedItem(loot->item_secondary_rare);
    }

    // ---- Clear Sphere -------------------------------------------------------------------------------------------

    // The stat sphere that filled this node, or 0: the node gives a stat and the grid did not have that node type
    // there at the start of the game. Only the modded Expert grid is known.
    private static ushort statSphereUsedOn(int node_idx)
    {
        if (Globals.save_data->config_grid_type != SphereGridChange.EXPERT_GRID_TYPE) return 0;
        if (node_idx < 0 || node_idx >= SphereGridChange.EXPERT_NODE_COUNT || !gridDataLayoutOk()) return 0;

        NodeType now = Globals.SphereGrid.lpamng->nodes[node_idx].node_type;
        if (now == NodeType.NULL || (byte)now == SphereGridChange.expert_ptr[node_idx]) return 0;

        SphereTargets stat = excelEntry<SphereGridNodeType>(NodeTypeTable, (int)now)->sphere_effect;
        return StatSphereItems.GetValueOrDefault(stat);
    }

    // The game asks this for every node when it shows where a sphere can go, and again when the sphere is used.
    public int h_AbmapCanUseSphere(int special_role, int node_idx, SphereGridNodeType* node_type, int chr_id)
    {
        int usable = AbmapCanUseSphere.chain_from(hook_AbmapCanUseSphere).fnptr!(special_role, node_idx, node_type, chr_id);
        if (special_role == ClearSphereRole && usable != 0 && statSphereUsedOn(node_idx) == 0) return 0;
        return usable;
    }
}
