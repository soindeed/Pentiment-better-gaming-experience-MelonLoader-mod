# Pentiment Better Gaming Experience

A MelonLoader mod for **Pentiment** that adds three quality-of-life controls.

> **AI-generated project notice**
>
> This project — including this README — was generated 100% by AI. While it works well on the publisher's machine, there is no guarantee it will run correctly on yours.
>
> Please do not expect issues submitted here to be resolved: I will only relay your problem to my AI agent and hope it can solve it. If you are able to, please troubleshoot and solve problems yourself — I personally know nothing about game mod development.

## Features

| Feature | Default keyboard | Default gamepad | Description |
| --- | --- | --- | --- |
| Skip Typewriter | `G` | Right Trigger | Instantly finishes the current dialogue text and advances. |
| Reveal Text | `H` | Left Trigger | Instantly finishes the current dialogue text without advancing. |
| Speed Boost | `Y` (hold) | RB (hold) | Moves the player at 3x speed while free movement is available. |

Speed Boost automatically returns to normal speed when the game disables free movement (dialogue, cutscenes, scripted movement), so it cannot affect those sequences.

All three bindings can be changed in game under **Options → Controls → Game Controls**. The three rows appear below **Quick Response 6**, with separate keyboard and gamepad columns. Bindings are stored in `UserData/MelonPreferences.cfg` and survive restarts.

## Requirements

- **Pentiment** 1.3 (Steam), Unity 2021.3.45f2
- **MelonLoader** 0.7.x (tested with 0.7.3 Open-Beta)
- .NET 6 runtime (installed with MelonLoader)

## Installation (prebuilt)

1. Install [MelonLoader](https://melonwiki.xyz/) into the Pentiment folder and launch the game once so MelonLoader generates `MelonLoader/Il2CppAssemblies`.
2. Copy `dist/PentimentSkipTypewriter.dll` into:

   ```
   <Pentiment>\Mods\PentimentSkipTypewriter.dll
   ```

3. Launch the game. The mod prints `Input actions initialized.` in `MelonLoader/Latest.log` once the game input is ready.

## Building from source

1. Install MelonLoader and launch the game once to generate `MelonLoader/Il2CppAssemblies`.
2. Build with the game folder passed as a property:

   ```powershell
   dotnet build .\src -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Pentiment"
   ```

   Or run the helper script:

   ```powershell
   .\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\Pentiment"
   ```

   The script also accepts the `PENTIMENT_DIR` environment variable.

3. The output DLL is written to `src/bin/Release/net6.0/PentimentSkipTypewriter.dll`.

## Notes

- This mod changes runtime input actions and UI rows of the game; it is intended for the Steam version listed above.
- If the game is launched without MelonLoader's generated assemblies, the mod cannot be built or loaded.
- No network connection is required by the mod itself.
