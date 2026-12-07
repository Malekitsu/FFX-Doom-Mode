using Fahrenheit;
using Windows.Win32.System.Memory;

namespace ffx_doom;

// Japanese voices with the text of the language the player chose.
// Apart from the text language the game keeps a region (0 Japan, 1 US, 2 Europe, 3 Asia: the first field of its
// language manager, set from the chosen language by FFX.exe 0x2DB090). Two places pick files by region, and here
// both read region 0:
// - the sound manager (0x307080, one caller) takes the voices and the sound effects: the US files for regions 1
//   and 2, the Japanese ones for the others, which is what Korean and Chinese already get;
// - the video list (0x2D82F0, called once while the game starts) is Video/JP/FFX_VideoList.txt instead of the US
//   one: every video is its _jp.webm (the voices are in the video files). Korean and Chinese already play those:
//   their list differs only in the ending, END_asia.
// The logo, the subtitles of the side story video in the start menu and whatever else asks for the region still
// get the real one.
// Found on 2026-12-04 (sound) and 2026-12-05 (videos) in the FFX.exe Fahrenheit alpha12 supports.
// On or off: the "Japanese Voices" option (Settings.cs), read when the mod starts.
public unsafe partial class MyModule
{
    // "mov edi, [eax]" (8B 38): the region, read from the language manager.
    private const nint   SoundRegionRead = 0x307089;
    private const ushort ReadRegion      = 0x388B;
    private const ushort RegionJapan     = 0xFF33; // "xor edi, edi" (33 FF): region 0

    // "mov eax, [eax]" (8B 00): the region, read by the video list right before its switch on it.
    private const nint   VideoRegionRead  = 0x2D8312;
    private const ushort VideoReadRegion  = 0x008B;
    private const ushort VideoRegionJapan = 0xC033; // "xor eax, eax" (33 C0): region 0

    private static void patchJapaneseVoices()
    {
        if (!JapaneseVoicesOption.On) return;

        if (patchRegionRead(SoundRegionRead, ReadRegion, RegionJapan))
            logger.Info("Japanese voices: the sound manager reads region 0 (Japan) for voices and sound effects");
        if (patchRegionRead(VideoRegionRead, VideoReadRegion, VideoRegionJapan))
            logger.Info("Japanese voices: the video list reads region 0 (Japan): videos in Japanese");
    }

    // A place that is not the game's own code means another FFX.exe: nothing is changed there then.
    private static bool patchRegionRead(nint at, ushort read, ushort japan)
    {
        if (FhUtil.get_at<ushort>(at) != read)
        {
            logger.Error($"Japanese voices: FFX.exe+0x{at:X} is not the read of the region, left unchanged");
            return false;
        }

        ushort* code = FhUtil.ptr_at<ushort>(at);
        using (new FhVirtualProtectScope<ushort>(code, PAGE_PROTECTION_FLAGS.PAGE_EXECUTE_READWRITE)) *code = japan;
        return true;
    }
}
