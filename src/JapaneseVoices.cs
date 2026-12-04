using Fahrenheit;
using Windows.Win32.System.Memory;

namespace ffx_doom;

// Japanese voices with the text of the language the player chose.
// Apart from the text language the game keeps a region (0 Japan, 1 US, 2 Europe, 3 Asia: the first field of its
// language manager, set from the chosen language by FFX.exe 0x2DB090). The sound manager takes the voices and the
// sound effects from the region in one function (0x307080, one caller): the US files for regions 1 and 2, the
// Japanese ones for the others, which is what Korean and Chinese already get. Here that function reads region 0.
// Only the sound: the videos (their voices are in the video files, picked by region at 0x2D8300), the logo and
// whatever else asks for the region still get the real one.
// Found on 2026-12-04 in the FFX.exe Fahrenheit alpha12 supports.
public unsafe partial class MyModule
{
    // false: the voices of the chosen language, as in the game.
    private static readonly bool JapaneseVoices = true;

    // "mov edi, [eax]" (8B 38): the region, read from the language manager.
    private const nint   SoundRegionRead = 0x307089;
    private const ushort ReadRegion      = 0x388B;
    private const ushort RegionJapan     = 0xFF33; // "xor edi, edi" (33 FF): region 0

    // A place that is not the game's own code means another FFX.exe: nothing is changed then.
    private static void patchJapaneseVoices()
    {
        if (!JapaneseVoices) return;

        if (FhUtil.get_at<ushort>(SoundRegionRead) != ReadRegion)
        {
            logger.Error($"Japanese voices not applied: FFX.exe+0x{SoundRegionRead:X} is not the read of the region");
            return;
        }

        ushort* read = FhUtil.ptr_at<ushort>(SoundRegionRead);
        using (new FhVirtualProtectScope<ushort>(read, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE)) *read = RegionJapan;
        logger.Info("Japanese voices: the sound manager reads region 0 (Japan) for voices and sound effects");
    }
}
