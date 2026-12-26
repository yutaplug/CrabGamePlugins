# CustomPing

BepInEx plugin for Crab Game that replaces the ping shown in the player list (Tab) with a number from a config file. Sister project of NoMuck (`../NoMuck`) and set up the same way.

## Build

```powershell
dotnet build -c Release
```

- The build also copies `CustomPing.dll` into the game's `BepInEx/plugins`. Close the game first, or the DLL is locked and the copy fails.
- If the game is installed elsewhere, add `-p:GameDir="D:/path/to/Crab Game"`.
- References come from `BepInEx/core` and `BepInEx/unhollowed`. BepInEx generates `unhollowed` the first time the game runs with it.
- There are no automated tests. Check changes in game and in `BepInEx/LogOutput.log`.

## Environment

- BepInEx 6.0.0-be.577, IL2CPP, Unity 2020.3.21. This build uses **Unhollower** (`UnhollowerBaseLib`, `BepInEx.IL2CPP`), not the newer Il2CppInterop, so examples for current BepInEx 6 builds need adapting.
- Target framework is `netstandard2.1`.

## Files

- `Plugin.cs`: entry point. Finds the target method and applies the patch.
- `Settings.cs`: `Enabled` and `Ping` entries, plus reloading when the file changes.
- `Patches.cs`: the Harmony prefix.

User config is `BepInEx/config/CustomPing.cfg`, created on first launch.

## How ping works in the game

Worked out by disassembling `GameAssembly.dll`:

1. The client pings the host and keeps recent round-trip times (`PingServer`, `AddPing`).
2. On a repeating timer it averages them and calls the static `SendClientPing(int)`. **This is what we patch.**
3. The host's `GetClientPing` stores the number for that client without validating it.
4. On another timer the host sends everyone's stored pings to the lobby (`SendPlayerPings`).
5. Each client's `PlayerPings` handler writes them to its player objects, and the Tab row's `SetPlayer` displays them.

Consequences:

- The custom ping is seen by the whole lobby, not only locally.
- It only changes the reported number, not real latency. The game's own debug overlay uses `GetPing` and still shows the real value.
- The timers run every 2 to 5 seconds, so a change takes a few seconds to appear.

## Gotchas

- Class names are obfuscated and can change with game updates. Find types by surviving member names (e.g. `SendClientPing`), never by names like `MonoBehaviourPublicInpabyInInInUnique`.
- Methods with `_PDM_` in the name are mostly unused decoy copies left by the obfuscator. Several contain slightly altered logic, so don't patch them or trust them as reference.
- The methods calling `SendClientPing` have obfuscated names and decoy copies. Patch `SendClientPing` itself, not its callers.
- When scanning all types, use plain reflection. `AccessTools.DeclaredMethod` logs a HarmonyX warning for every type that doesn't match.
- Harmony prefixes use positional arguments (`__0`), because the parameter names are not the originals.
