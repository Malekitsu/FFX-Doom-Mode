using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Fahrenheit;
using Fahrenheit.Events;
using Fahrenheit.FFX;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// Return Spheres reset a character's Sphere Grid. Using one puts the character back on their starting node with
// only the nodes they had at the start of the game, and gives back the sphere levels they spent to move
// and the spheres they used to activate the lost nodes.
public unsafe partial class MyModule
{
    // Sphere.special_role of the Return Sphere (sphere.bin entry 17, item 0x2060). Friend, Teleport and Warp Spheres
    // are 14, 13 and 15: they go through the same game function and keep their normal behavior.
    private const int ReturnSphereRole = 12;

    private const int GridCharacters = 7; // Tidus .. Rikku, one bit each in activated_by

    // The new game tables in FFX.exe, the ones the game itself reads when it fills the grid of a new save.
    // There is one block per grid type (SaveData.config_grid_type: 0 original, 1 standard, 2 expert).
    private const nint StartNodeTable     = 0x886C00; // 7 x u16: the starting node of each character
    private const nint StartNodeBlock     = 0x10;
    private const nint InitialNodesTable  = 0x886C5C; // 7 x pointer: each character's nodes active from the start, a u16 list ending in 0xFFFF
    private const nint InitialNodesBlock  = 0x48;
    private const ushort NodeListEnd      = 0xFFFF;

    // Pointers to the kernel tables the game has loaded; MsGetExcelData looks an entry up in them.
    private const nint ItemTable     = 0xD2A940;  // item.bin: PCommand
    private const nint NodeTypeTable = 0x16860E0; // panel.bin: SphereGridNodeType
    private const nint SphereTable   = 0x16860E4; // sphere.bin: Sphere

    private const int  ItemIdBase = 0x2000;
    private const byte NoSphere   = 0xFF;    // PCommandData.sphere_grid_role of an item that is not a sphere

    // Nodes activated with a sphere other than the one their type normally takes (Blk Magic Sphere, Master Sphere...):
    // (character, node) -> item. Every other node gives back the sphere its type takes, which the game data knows.
    // Kept with each save game through Fahrenheit's local state.
    private static readonly Dictionary<(byte chr, ushort node), ushort> specialActivations = new();
    private bool _sphereRecordsLoaded;
    private const byte StateVersion = 2;   // 1: special activations, limited spheres; 2: + nodes filled by stat spheres

    // ---- game data ----------------------------------------------------------------------------------------------

    private static byte* excelTable(nint table) => (byte*)FhUtil.get_at<nint>(table);

    // The header of a table the game has loaded: Fahrenheit's ExcelHeader, right after the ExcelProlog. The game's
    // tables have only one (ExcelProlog.header_count is always 1). Null while the game has not loaded the table.
    private static ExcelHeader* excelHeader(nint table)
    {
        byte* container = excelTable(table);
        return container == null ? null : (ExcelHeader*)(container + sizeof(ExcelProlog));
    }

    private static T* excelEntry<T>(nint table, int idx) where T : unmanaged
        => (T*)FhCall.MsGetExcelData.fnptr!(idx, (nint)excelTable(table), null);

    // Fahrenheit's structs are trusted only if they are as big as the entries of the tables the game loaded.
    private static bool gridDataLayoutOk()
        => sizeof(PCommand)           == excelHeader(ItemTable)->element_size
        && sizeof(Sphere)             == excelHeader(SphereTable)->element_size
        && sizeof(SphereGridNodeType) == excelHeader(NodeTypeTable)->element_size;

    // The item that activates nodes of this type from an adjacent node (Power, Mana, Speed, Ability or Fortune Sphere); 0 if none.
    private static ushort standardSphereItem(NodeType node_type)
    {
        if (node_type == NodeType.NULL) return 0;
        SphereTargets effect = excelEntry<SphereGridNodeType>(NodeTypeTable, (int)node_type)->sphere_effect;

        ExcelHeader* items = excelHeader(ItemTable);
        for (int idx = items->index_first; idx <= items->index_last; idx++)
        {
            byte sphere_idx = excelEntry<PCommand>(ItemTable, idx)->command_pdata.sphere_grid_role;
            if (sphere_idx == NoSphere) continue;

            Sphere* sphere = excelEntry<Sphere>(SphereTable, sphere_idx);
            if (sphere->type == SphereBehavior.ACTIVATOR && sphere->range == SphereRange.NORMAL && (sphere->activates & effect) != 0)
                return (ushort)(ItemIdBase + idx);
        }
        return 0;
    }

    // ---- hooks --------------------------------------------------------------------------------------------------

    // Every sphere used on the grid goes through here: the game checks it, takes it from the inventory and applies it.
    public void h_AbmapUseItem(int chr_id, int node_idx, int item_id)
    {
        LpAbilityMapEngine* grid       = Globals.SphereGrid.lpamng;
        byte                chr_bit    = (byte)(1 << chr_id);
        bool                was_active = (grid->nodes[node_idx].activated_by & chr_bit) != 0;

        sphereInUse = item_id;   // for recordNodeChange (spheres.cs), reached from inside this call
        AbmapUseItem.chain_from(h_AbmapUseItem).fnptr!(chr_id, node_idx, item_id);
        sphereInUse = 0;

        byte active_now = grid->nodes[node_idx].activated_by;
        if (!was_active && (active_now & chr_bit) != 0 && gridDataLayoutOk()
            && item_id != standardSphereItem(grid->nodes[node_idx].node_type))
        {
            specialActivations[((byte)chr_id, (ushort)node_idx)] = (ushort)item_id;
        }

        // A record lives only while its node is active for that character: a Clear Sphere switches a node off for everyone.
        for (byte chr = 0; chr < GridCharacters; chr++)
            if ((active_now & (1 << chr)) == 0) specialActivations.Remove((chr, (ushort)node_idx));
    }

    public int h_AbmapUseSphere(int special_role, int node_idx, int chr_id)
    {
        // The game then warps the character to node_idx with its own animation: for a reset that is the starting node.
        if (special_role == ReturnSphereRole) node_idx = resetSphereGrid(chr_id);

        // The game empties the node and switches it off for everyone; the stat sphere that filled it goes back (spheres.cs).
        ushort undone_sphere = special_role == ClearSphereRole ? statSphereUsedOn(node_idx) : (ushort)0;

        int result = AbmapUseSphere.chain_from(h_AbmapUseSphere).fnptr!(special_role, node_idx, chr_id);

        if (undone_sphere != 0)
        {
            giveBackItem(undone_sphere, 1);
            logger.Info($"Clear Sphere: node {node_idx} emptied, item 0x{undone_sphere:X4} given back");
        }
        return result;
    }

    // ---- reset --------------------------------------------------------------------------------------------------

    // Returns the character's starting node.
    private int resetSphereGrid(int chr_id)
    {
        LpAbilityMapEngine* grid      = Globals.SphereGrid.lpamng;
        nint                grid_type = (nint)Globals.save_data->config_grid_type;
        byte                chr_bit   = (byte)(1 << chr_id);

        bool[] had_node = new bool[grid->node_count];
        for (int i = 0; i < grid->node_count; i++)
        {
            had_node[i] = (grid->nodes[i].activated_by & chr_bit) != 0;
            grid->nodes[i].activated_by &= (byte)~chr_bit;
        }
        for (int i = 0; i < grid->link_count; i++) grid->links[i].activated_by &= (byte)~chr_bit;

        ushort* initial_node = (ushort*)FhUtil.get_at<nint>(InitialNodesTable + InitialNodesBlock * grid_type + sizeof(nint) * chr_id);
        for (; *initial_node != NodeListEnd; initial_node++) grid->nodes[*initial_node].activated_by |= chr_bit;

        string spheres = refundSpheres(grid, chr_id, had_node);

        // Both counters are bytes. What does not fit in slv_available stays in slv_spent, so the character's
        // level (spent + available, see HMsApUp) is the same before and after.
        PlySave* ply      = &Globals.save_data->ply_saves[chr_id];
        int      refunded = Math.Min(ply->slv_spent, byte.MaxValue - ply->slv_available);
        ply->slv_available = (byte)(ply->slv_available + refunded);
        ply->slv_spent     = (byte)(ply->slv_spent - refunded);

        // The same refresh the game runs after a node is activated: grid on screen -> save data,
        // then stats and abilities rebuilt from the save data, then the ability lists of the grid screen.
        grid->should_update_node = -1;
        AbmapStoreToSave.fnptr!();
        FhCall.eiAbmParaGet.fnptr!();
        syncGridAbilities(chr_id);   // the game keeps the abilities of the nodes just switched off
        AbmapRefreshMenus.fnptr!();

        ushort start_node = FhUtil.get_at<ushort>(StartNodeTable + StartNodeBlock * grid_type + sizeof(ushort) * chr_id);
        logger.Info($"Sphere Grid reset: character {chr_id}, {refunded} S.Lv given back ({ply->slv_available} available), back to node {start_node}; spheres given back: {spheres}");
        return start_node;
    }

    // ---- abilities of the grid ---------------------------------------------------------------------------------

    // The grid totals eiAbmParaGet rebuilds from the active nodes (SaveData+0x9370), one entry per character:
    // HP, MP, the eight stats, then the abilities of the character's active nodes, with the bits of PlySave.abi_map.
    private const nint GridTotalsTable     = 0xD35E00;
    private const int  GridTotalsSize      = 0x1C;
    private const int  GridTotalsAbilities = 0x10;
    private const int  AbilityWords        = 6;       // abi_map: one bit per command 0x3000 + n, 16 to a word
    private const int  CommandIdBase       = 0x3000;

    // The game only adds the abilities of active nodes to a character's (MsSetSaveParam, FFX.exe 0x38662C:
    // abi_map |= the totals'), it never takes one away: in the game a node never goes off. A Return Sphere switches
    // nodes off, so here the abilities a grid node can give are set again from the active nodes alone. The others
    // (Attack, Item, Overdrives, Ronso Rages...) are not touched; no character starts with a grid ability other than
    // from its starting nodes (ply_save.bin, checked on 2026-12-04). Needs eiAbmParaGet first: the totals are its result.
    private static void syncGridAbilities(int chr_id)
    {
        if (!gridDataLayoutOk()) return;

        // The abilities any node type of the grid gives (panel.bin).
        ushort*      mask  = stackalloc ushort[AbilityWords];
        ExcelHeader* types = excelHeader(NodeTypeTable);
        for (int idx = types->index_first; idx <= types->index_last; idx++)
        {
            SphereGridNodeType* type = excelEntry<SphereGridNodeType>(NodeTypeTable, idx);
            int bit = type->ability_id - CommandIdBase;
            if ((type->sphere_effect & SphereTargets.ABILITY) == 0 || bit < 0 || bit >= AbilityWords * 16) continue;
            mask[bit / 16] |= (ushort)(1 << (bit % 16));
        }

        PlySave* ply     = &Globals.save_data->ply_saves[chr_id];
        ushort*  learned = (ushort*)&ply->abi_map;
        ushort*  active  = (ushort*)(FhUtil.ptr_at<byte>(GridTotalsTable) + GridTotalsSize * chr_id + GridTotalsAbilities);
        int      removed = 0;
        for (int w = 0; w < AbilityWords; w++)
        {
            ushort kept = (ushort)((learned[w] & ~mask[w]) | active[w]);
            removed   += System.Numerics.BitOperations.PopCount((uint)(learned[w] & ~kept));
            learned[w] = kept;
        }
        if (removed > 0) logger.Info($"Sphere Grid: character {chr_id} loses {removed} abilities of nodes no longer active");
    }

    // One sphere for each node the character lost: the one recorded for it, or the one its type normally takes.
    // The inventory holds at most 99 of an item (MsSaveItemUse clamps), anything above is lost.
    private string refundSpheres(LpAbilityMapEngine* grid, int chr_id, bool[] had_node)
    {
        byte chr_bit = (byte)(1 << chr_id);
        if (!gridDataLayoutOk())
        {
            logger.Error("Sphere Grid reset: the game's item, sphere or node tables do not match Fahrenheit's structs, no sphere given back.");
            return "none";
        }

        SortedDictionary<ushort, int> refund = new();
        for (int i = 0; i < had_node.Length; i++)
        {
            bool recorded = specialActivations.Remove(((byte)chr_id, (ushort)i), out ushort item);
            if (!had_node[i] || (grid->nodes[i].activated_by & chr_bit) != 0) continue; // never had it, or keeps it

            if (!recorded) item = standardSphereItem(grid->nodes[i].node_type);
            if (item != 0) refund[item] = refund.GetValueOrDefault(item) + 1;
        }

        foreach ((ushort item, int count) in refund) giveBackItem(item, count);
        return refund.Count == 0 ? "none" : string.Join(", ", refund.Select(r => $"0x{r.Key:X4} x{r.Value}"));
    }

    // ---- saved with the game ------------------------------------------------------------------------------------

    // The per-save records of the sphere rules: special activations (here), limited spheres obtained and nodes
    // filled by stat spheres (spheres.cs). A new game starts without any. Called when the game fills the grid of a new save.
    internal static void resetSphereRecords()
    {
        specialActivations.Clear();
        statSphereNodes.Clear();
        foreach (ushort item in limitedSpheresObtained.Keys.ToArray()) limitedSpheresObtained[item] = 0;
    }

    // Fahrenheit calls load_local_state only for saves that have a state file, and raises PostLoadGame after it for every load.
    private void onGameLoaded(SaveLoadEventArgs args)
    {
        if (!_sphereRecordsLoaded) resetSphereRecords();
        _sphereRecordsLoaded = false;
        forgetBrotherhoodStage(); // Brotherhood.cs

        if (DebugOverwriteSaveGrid) debugOverwriteSaveGrid();
        applyCharacterBaseStats(newGame: false); // CharacterStats.cs
    }

    // ---- debug --------------------------------------------------------------------------------------------------

    // Every loaded save on the Expert grid gets the node types of the mod's grid file (abmap.cs), so a change to the
    // file reaches a game already started. Activations stay: an active node gives what its new type gives. A node a
    // stat sphere filled (spheres.cs) keeps its type. Must be false in a release.
    private const bool DebugOverwriteSaveGrid = false;

    private const int SaveGridAt = 0x21EC; // SaveData: the grid, 2 bytes per node (type, activated_by); unnamed in Fahrenheit

    private static void debugOverwriteSaveGrid()
    {
        if (Globals.save_data->config_grid_type != SphereGridChange.EXPERT_GRID_TYPE || SphereGridChange.expert_ptr == null) return;

        byte* save_grid = (byte*)Globals.save_data + SaveGridAt;
        int   changed   = 0;
        for (int node = 0; node < SphereGridChange.EXPERT_NODE_COUNT; node++)
        {
            byte mod_type = SphereGridChange.expert_ptr[node];
            if (statSphereNodes.ContainsKey((ushort)node) || save_grid[2 * node] == mod_type) continue;
            save_grid[2 * node] = mod_type;
            changed++;
        }
        if (changed == 0) return;

        FhCall.eiAbmParaGet.fnptr!(); // stats and abilities again from the grid, as the game does after a node changes
        logger.Info($"Debug: {changed} Sphere Grid nodes of the save set to the mod's grid file");
    }

    // Fahrenheit owns the stream: no flush, no close. It does not truncate an old file, so each list starts with its count.
    public override void save_local_state(FileStream local_state_file)
    {
        using MemoryStream buffer = new();
        using BinaryWriter writer = new(buffer);
        writer.Write(StateVersion);

        writer.Write(specialActivations.Count);
        foreach (((byte chr, ushort node), ushort item) in specialActivations)
        {
            writer.Write(chr);
            writer.Write(node);
            writer.Write(item);
        }

        writer.Write(limitedSpheresObtained.Count);
        foreach ((ushort item, int obtained) in limitedSpheresObtained)
        {
            writer.Write(item);
            writer.Write(obtained);
        }

        writer.Write(statSphereNodes.Count);
        foreach ((ushort node, ushort item) in statSphereNodes)
        {
            writer.Write(node);
            writer.Write(item);
        }

        writer.Flush();
        local_state_file.Write(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    public override void load_local_state(FileStream local_state_file, FhLocalStateInfo local_state_info)
    {
        resetSphereRecords();
        _sphereRecordsLoaded = true;
        try
        {
            using BinaryReader reader = new(local_state_file, Encoding.UTF8, leaveOpen: true);
            if (local_state_file.Length == 0) return;
            byte version = reader.ReadByte();
            if (version == 0 || version > StateVersion) return;

            for (int left = reader.ReadInt32(); left > 0; left--)
            {
                byte   chr  = reader.ReadByte();
                ushort node = reader.ReadUInt16();
                specialActivations[(chr, node)] = reader.ReadUInt16();
            }

            for (int left = reader.ReadInt32(); left > 0; left--)
            {
                ushort item     = reader.ReadUInt16();
                int    obtained = reader.ReadInt32();
                if (limitedSpheresObtained.ContainsKey(item)) limitedSpheresObtained[item] = obtained; // a sphere no longer limited is dropped
            }

            if (version < 2) return; // version 1 ended here
            for (int left = reader.ReadInt32(); left > 0; left--)
            {
                ushort node = reader.ReadUInt16();
                statSphereNodes[node] = reader.ReadUInt16();
            }
        }
        catch (EndOfStreamException)
        {
            resetSphereRecords();
            logger.Error("Sphere records: the saved state is cut short, ignored.");
        }
    }
}
