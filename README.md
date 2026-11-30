# FFX Doom Mode

A difficulty overhaul for FINAL FANTASY X (HD Remaster, Steam). Monsters keep their original behavior, but they hit harder, last longer and act faster. To win you have to use every mechanic the game gives you: status effects, buffs, aeons, Overdrives and smart Sphere Grid choices.

The mod runs on [Fahrenheit](https://github.com/fahrenheit-crew/fahrenheit) v1.0.0-alpha12.

## Requirements

- FINAL FANTASY X/X-2 HD Remaster on Steam, updated to the current version (the October 1st, 2026 update). Fahrenheit alpha12 supports no other version.
- The [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0), both x86 and x64.
- The [Visual C++ Redistributable](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist), both x86 and x64.
- [Fahrenheit v1.0.0-alpha12](https://github.com/fahrenheit-crew/fahrenheit/releases/tag/v1.0.0-alpha12).

## Installation

1. If you used an earlier Doom Mode release, delete `dinput8.dll` and the `fahrenheit` folder from the game folder first.
2. Extract the Fahrenheit release into a new folder anywhere on your disk.
3. Copy the `ffx_doom` folder into that folder's `mods` folder. Create `mods` if it does not exist.
4. In `mods`, create a file named `loadorder`, with no extension, that contains one line: `ffx_doom`.
5. Open a terminal in Fahrenheit's `bin` folder and run:
   ```
   .\fhstage0.exe "<game folder>\FFX.exe"
   ```
   To find the game folder, right-click the game in Steam and choose Manage > Browse local files. A shortcut with this command saves you typing it every time.
6. Choose **FINAL FANTASY X**. New games always use the Expert Sphere Grid: the mod removes the choice.

## Saves

The mod uses its own save set, stored in Fahrenheit's `saves` folder, and your normal saves are not touched. To continue an existing game, copy your save files from `Documents\SQUARE ENIX\FINAL FANTASY X&X-2 HD Remaster\FINAL FANTASY X` into `saves\<id>\default\FINAL FANTASY X`. That folder appears after the first launch.

## Building

Building needs the .NET SDK 10 or later:

```
dotnet build -c Release
```

The output goes to `artifacts/deploy/rel/mods/ffx_doom`. The project builds against the official `Fahrenheit.Sdk` package from NuGet, whose version must match the Fahrenheit release the mod runs on.

## License

The mod is MIT licensed: see [LICENSE](LICENSE). Fahrenheit is licensed under the LGPL 3.0 or later.
