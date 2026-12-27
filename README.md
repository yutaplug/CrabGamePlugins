# CrabGamePlugins

[![Build](https://github.com/yutaplug/CrabGamePlugins/actions/workflows/build.yml/badge.svg)](https://github.com/yutaplug/CrabGamePlugins/actions/workflows/build.yml)

[BepInEx](https://github.com/BepInEx/BepInEx) plugins for Crab Game.

| Plugin | What it does | Download |
|---|---|---|
| **AlwaysRun** | Run without holding the run key. Adds an "Always Run" checkbox to Settings > Controls. | [AlwaysRun.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/AlwaysRun.dll) |
| **CopyProfileLink** | Adds a "Copy Steam profile link" button to the menu behind the three dots in the player list (Tab). | [CopyProfileLink.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/CopyProfileLink.dll) |
| **CustomPing** | Shows a number of your choice as your ping in the player list. The whole lobby sees it. Type it at the top of the player list (Tab), or leave it empty to show your real ping. | [CustomPing.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/CustomPing.dll) |
| **FpsCounter** | Shows your FPS in the top left corner. | [FpsCounter.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/FpsCounter.dll) |
| **NewTagMod** | Fills in the lobby menu for tag (name, player limit, mode and maps). In lobbies you host, the game starts when someone joins and keeps going without the win screen or lobby, and the chat shows from how far away someone was tagged. Nobody can pick up snowballs. Also skips the intro view of each round. | [NewTagMod.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/NewTagMod.dll) |
| **NoMuck** | Turns off the chat profanity filter. | [NoMuck.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/NoMuck.dll) |
| **PluginManager** | Adds a Plugins tab to the settings to turn plugins on and off, see their versions and update them. Changes apply after a restart. | [PluginManager.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/PluginManager.dll) |
| **SohIsGay** | Joke plugin that fills the start menu with text. Only you see it. | [SohIsGay.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/SohIsGay.dll) |
| **UnlimitedFps** | Removes the FPS limit when it is set to 500 in the settings. Lower limits still work. Needs VSync off. | [UnlimitedFps.dll](https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/UnlimitedFps.dll) |

The downloads are always the latest build of `main`.

## Install

1. Download [BepInEx 6.0.0-be.577](https://builds.bepinex.dev/projects/bepinex_be/577/BepInEx_UnityIL2CPP_x64_ec79ad0_6.0.0-be.577.zip) and extract it into the Crab Game folder, next to `Crab Game.exe`. Newer builds may not work with these plugins.
2. Start the game once and close it again. The first start takes longer than usual.
3. Put the DLLs you want in `Crab Game/BepInEx/plugins`.

Settings are in `Crab Game/BepInEx/config`, one file per plugin, created the first time the game starts with it.

## Update

With PluginManager installed, open Settings > Plugins and click "Update all", then restart the game. It checks for new versions when the game starts, which you can turn off in its config file.

Without it, download the DLLs again and replace the old ones.

## Empty server list?

With BepInEx installed, Crab Game only lists lobbies of other modded players. This is the game's own filter, not a problem with these plugins. Lobby codes and Steam invites still work with everyone.

[AntiAntiBepinex](https://github.com/o7Moon/CrabGame.AntiAntiBepinex), a separate mod by o7Moon, removes this filter so you see the normal lobbies. It does this by turning off the game's mod check, so some hosts may not be happy about it.

## Build

With the [.NET SDK](https://dotnet.microsoft.com/download) installed:

```powershell
dotnet build -c Release
```

If Crab Game is installed, this also copies the plugins into it, so close the game first. See [CLAUDE.md](CLAUDE.md) for how the plugins work.
