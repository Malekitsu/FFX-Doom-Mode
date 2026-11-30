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
    private const string STANDARD_FILE = "sphere-grid-standard.bin";
    private const string EXPERT_FILE = "sphere-grid-expert.bin";

    private const int STANDARD_NODE_COUNT = 860;
    private const int EXPERT_NODE_COUNT = 828;

    public static byte* standard_ptr;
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
        nint temp_standard_ptr = (nint)0;
        nint temp_expert_ptr = (nint)0;

        alloc_file(Path.Combine(resources_dir.FullName, "grid", STANDARD_FILE), ref temp_standard_ptr);
        alloc_file(Path.Combine(resources_dir.FullName, "grid", EXPERT_FILE), ref temp_expert_ptr);

        SphereGridChange.standard_ptr = (byte*)temp_standard_ptr;
        SphereGridChange.expert_ptr = (byte*)temp_expert_ptr;

        logger.Info("Grid over");
    }

    public static void change_sphere_grid(byte* save_sphere_grid)
    {
        MyModule.ChangeSphereGrid.chain_from(MyModule.hook_ChangeSphereGrid).fnptr!(save_sphere_grid);

        byte* changed_grid_ptr = Globals.save_data->config_grid_type == 2
                ? expert_ptr
                : Globals.save_data->config_grid_type == 1
                        ? standard_ptr
                        : null;
        // add stuff for it if you want to support it, players can't usually access it anyway
        if (changed_grid_ptr == null) return;
        logger.Info("Grid Changed");
        int node_count = changed_grid_ptr == expert_ptr ? EXPERT_NODE_COUNT : STANDARD_NODE_COUNT;
        for (int i = 0; i < node_count; i++)
        {
            *save_sphere_grid = *changed_grid_ptr;
            save_sphere_grid += 2;
            changed_grid_ptr += 1;
        }
    }
}