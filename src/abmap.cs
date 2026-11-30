using Fahrenheit.FFX;
using static ffx_doom.MyModule;
using System.IO;
using System.Runtime.InteropServices;
using System;
using Fahrenheit;
using System.Diagnostics;

namespace ffx_doom;

public static unsafe class SphereGridChange
{
    // Under the mod's resources folder (src/resources/grid, copied by the Fahrenheit SDK).
    private const string EXPERT_FILE = "sphere-grid-expert.bin";

    internal const int  EXPERT_NODE_COUNT = 828;
    internal const uint EXPERT_GRID_TYPE  = 2;   // SaveData.config_grid_type

    // One byte per node: the node types the modded Expert grid starts with.
    public static byte* expert_ptr;

    private static void alloc_file(string path, ref nint ptr)
    {
        using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            int len = (int)fs.Length;
            ptr = Marshal.AllocHGlobal(len);
            byte[] buf = new byte[len];
            fs.ReadExactly(buf, 0, len);
            Marshal.Copy(buf, 0, ptr, len);
        }
    }

    // Called from MyModule.init: the mod folder is only known there (Fahrenheit can be installed anywhere).
    public static void load(DirectoryInfo resources_dir)
    {

        logger.Info("Grid Starting");
        nint temp_expert_ptr = (nint)0;

        alloc_file(Path.Combine(resources_dir.FullName, "grid", EXPERT_FILE), ref temp_expert_ptr);

        SphereGridChange.expert_ptr = (byte*)temp_expert_ptr;

        logger.Info("Grid over");
    }

    public static void change_sphere_grid(byte* save_sphere_grid)
    {
        MyModule.ChangeSphereGrid.chain_from(MyModule.hook_ChangeSphereGrid).fnptr!(save_sphere_grid);

        // The game only fills the grid of a new save: nothing recorded for the previous game applies to it.
        MyModule.resetSphereRecords();

        // Only the Expert grid is modded: the new game event (efl test20.ebp) no longer offers the choice and always sets 2.
        // Any other type keeps the game's own grid.
        if (Globals.save_data->config_grid_type != EXPERT_GRID_TYPE) return;
        byte* changed_grid_ptr = expert_ptr;
        logger.Info("Grid Changed");
        for (int i = 0; i < EXPERT_NODE_COUNT; i++)
        {
            *save_sphere_grid = *changed_grid_ptr;
            save_sphere_grid += 2;
            changed_grid_ptr += 1;
        }
    }
}