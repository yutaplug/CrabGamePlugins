# CrabGamePlugins

[![Build](https://github.com/yutaplug/CrabGamePlugins/actions/workflows/build.yml/badge.svg)](https://github.com/yutaplug/CrabGamePlugins/actions/workflows/build.yml)

[BepInEx](https://github.com/BepInEx/BepInEx) plugins for Crab Game.

| Plugin | What it does | Download |
|---|---|---|
| **AlwaysRun** | Run without holding the run key. Adds an "Always Run" checkbox to Settings > Controls. | [AlwaysRun.dll](https://nightly.link/yutaplug/CrabGamePlugins/workflows/build/main/AlwaysRun.zip) |
| **CustomPing** | Shows a number of your choice as your ping in the player list. The whole lobby sees it. | [CustomPing.dll](https://nightly.link/yutaplug/CrabGamePlugins/workflows/build/main/CustomPing.zip) |
| **NewTagMod** | Fills in the lobby menu for tag (name, player limit, mode and maps). In lobbies you host, the game starts when someone joins and keeps going without the win screen or lobby. | [NewTagMod.dll](https://nightly.link/yutaplug/CrabGamePlugins/workflows/build/main/NewTagMod.zip) |
| **NoMuck** | Turns off the chat profanity filter. | [NoMuck.dll](https://nightly.link/yutaplug/CrabGamePlugins/workflows/build/main/NoMuck.zip) |
| **PluginManager** | Adds a Plugins tab to the settings to turn plugins on and off. Changes apply after a restart. | [PluginManager.dll](https://nightly.link/yutaplug/CrabGamePlugins/workflows/build/main/PluginManager.zip) |
| **SohIsGay** | Joke plugin that fills the start menu with text. Only you see it. | [SohIsGay.dll](https://nightly.link/yutaplug/CrabGamePlugins/workflows/build/main/SohIsGay.zip) |

The downloads are always the latest build of `main`, as a zip with the DLL inside.

## Install

1. Install BepInEx 6 for IL2CPP games (x64) in the Crab Game folder. The plugins are made for build `6.0.0-be.577`; newer builds may not work.
2. Start the game once and close it again.
3. Extract the DLLs you want into `Crab Game/BepInEx/plugins`.

Settings are in `Crab Game/BepInEx/config`, one file per plugin, created the first time the game starts with it.

## Build

With the [.NET SDK](https://dotnet.microsoft.com/download) installed:

```powershell
dotnet build -c Release
```

If Crab Game is installed, this also copies the plugins into it, so close the game first. See [CLAUDE.md](CLAUDE.md) for how the plugins work.
