using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ffx_doom;

// The mod's options, in a text file the player edits: settings.ini in the mod's folder (fahrenheit\mods\ffx_doom).
// One line per option, "<name> = true" or "= false"; lines starting with # are comments. Read once, when the game
// starts: a change applies at the next start.
// The file is not part of the mod's files, so an update never overwrites it: the mod writes it with every option at
// its default the first time, and adds an option a newer version brings to the end of the player's file.
public unsafe partial class MyModule
{
    private sealed class Option(string name, bool defaultValue, string help)
    {
        public readonly string Name    = name;
        public readonly bool   Default = defaultValue;
        public readonly string Help    = help;
        public          bool   On      = defaultValue;
    }

    private static readonly Option JapaneseVoicesOption = new("Japanese Voices", false,
        "Japanese voices and sound effects, in the game and in the videos, with the text in your language.");
    private static readonly Option BattleMenuLatencyFix = new("Battle Menu Latency Fix", true,
        "Battle menu pages respond at once, without their opening wait and slide-in.");
    private static readonly Option RestoreFormationOption = new("Restore Formation After Battle", true,
        "After a battle the party goes back to the formation it had before it.");
    private static readonly Option SpoilsAbilitiesOption = new("Gear Abilities In Loot Screen", true,
        "The loot screen lists the abilities of each piece of gear under its name.");

    private static readonly Option[] Options = [JapaneseVoicesOption, BattleMenuLatencyFix, RestoreFormationOption, SpoilsAbilitiesOption];

    private const string SettingsFile = "settings.ini";

    // From init, before anything reads an option. A file that cannot be read or written leaves every option at its
    // default: the game still starts.
    private static void loadSettings(DirectoryInfo modDir)
    {
        string path = Path.Combine(modDir.FullName, SettingsFile);
        try
        {
            if (!File.Exists(path))
            {
                File.WriteAllLines(path, ["# FFX Doom Mode settings. true = on, false = off. Read when the game starts.", ""]);
                appendOptions(path, Options);
                logger.Info($"Settings: wrote {path} with the defaults");
                return;
            }

            var found = new HashSet<Option>();
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;

                int eq = line.IndexOf('=');
                Option? option = eq < 0 ? null : Options.FirstOrDefault(o => string.Equals(o.Name, line[..eq].Trim(), StringComparison.OrdinalIgnoreCase));
                if (option == null)
                {
                    logger.Warning($"Settings: unknown line \"{line}\" in {SettingsFile}");
                    continue;
                }

                found.Add(option);
                switch (line[(eq + 1)..].Trim().ToLowerInvariant())
                {
                    case "true"  or "on"  or "yes" or "1": option.On = true;  break;
                    case "false" or "off" or "no"  or "0": option.On = false; break;
                    default: logger.Warning($"Settings: \"{line}\" is not true or false; {option.Name} stays {option.Default}"); break;
                }
            }

            Option[] missing = Options.Where(o => !found.Contains(o)).ToArray();
            if (missing.Length > 0) appendOptions(path, missing);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.Error($"Settings: {path} could not be read or written ({e.Message}); every option is at its default");
        }

        logger.Info("Settings: " + string.Join(", ", Options.Select(o => $"{o.Name} = {o.On}")));
    }

    private static void appendOptions(string path, IEnumerable<Option> options) =>
        File.AppendAllLines(path, options.SelectMany(o => new[] { $"# {o.Help}", $"{o.Name} = {(o.Default ? "true" : "false")}", "" }));
}
