# CrabGamePlugins

BepInEx plugins for Crab Game, one folder and project per plugin:

- `CustomPing`: replaces the ping shown in the player list with a number from a config file. Details in `CustomPing/CLAUDE.md`.
- `NoMuck`: turns off the chat profanity filter.
- `SohIsGay`: fills the start menu with joke text. Details in `SohIsGay/CLAUDE.md`.

## Build

```powershell
dotnet build -c Release              # all plugins
dotnet build NoMuck -c Release       # one plugin
```

- Each build also copies the DLL into the game's `BepInEx/plugins`. Close the game first, or the DLLs are locked and the copy fails.
- If the game is installed elsewhere, add `-p:GameDir="D:/path/to/Crab Game"`.
- To add a plugin, create its folder and project, then run `dotnet sln add <folder>`.

## Git

- Never add Claude as a contributor: no `Co-Authored-By` lines in commits and no "Generated with Claude Code" lines in pull requests.
