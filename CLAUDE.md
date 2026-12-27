# CrabGamePlugins

BepInEx plugins for Crab Game, one folder and project per plugin:

- `AlwaysRun`: runs without holding the run key. Adds a checkbox to Settings > Controls.
- `CopyProfileLink`: adds a button that copies a player's Steam profile link to the menu behind the three dots in the player list (Tab).
- `CustomPing`: replaces the ping shown in the player list (Tab) with a number of your choice, typed at the top of that list or in the config file.
- `FpsCounter`: shows the FPS in the top left corner. Local only.
- `NewTagMod`: fills in the lobby creation menu for tag (name, player limit, mode and maps), keeps the game going without the lobby or win screen, skips the intro view, shows tag distances in the chat and blocks snowballs.
- `NoMuck`: turns off the chat profanity filter.
- `PluginManager`: adds a Plugins tab to the settings to turn plugins on and off, see their versions and update them from GitHub.
- `SohIsGay`: joke plugin that fills the start menu with "soh is gay" text. Local only.
- `UnlimitedFps`: removes the FPS limit when it is set to 500 or more.

This is the only `CLAUDE.md`. Document every plugin here, not in its own folder.

## Build

```powershell
dotnet build -c Release              # all plugins
dotnet build NoMuck -c Release       # one plugin
```

- Each build also copies the DLL into the game's `BepInEx/plugins`. Close the game first, or the DLLs are locked and the copy fails.
- If the game is installed elsewhere, add `-p:GameDir="D:/path/to/Crab Game"`.
- References come from `BepInEx/core` and `BepInEx/unhollowed`. BepInEx generates `unhollowed` the first time the game runs with it.
- Without the game, as on GitHub, the build uses the reference assemblies in `lib` instead and copies nothing. They have names and signatures but no code. `Directory.Build.props` picks between the two.
- To add a plugin, create its folder and project, then run `dotnet sln add <folder>`. Also add it to the table in `README.md`.
- User config is `BepInEx/config/<plugin>.cfg`, created on first launch.

### Versions

When a plugin changes, raise its version by 0.0.1 (1.0.1, then 1.0.2), both in `VERSION` in `Plugin.cs` and in `<Version>` in the project file. Once per push is enough. Without that, PluginManager does not offer the update. The build on GitHub fails if the two differ.

### Reference assemblies

If a plugin needs another DLL, or a game update changes one, make a new copy with [Refasmer](https://github.com/JetBrains/Refasmer) (`dotnet tool install -g JetBrains.Refasmer.CliTool`). Never put the original DLLs in the repo.

```powershell
refasmer --public --omit-non-api-members=false -O lib/unhollowed "<game>/BepInEx/unhollowed/<name>.dll"
```

### Downloads

On every push to `main` that changes more than Markdown files, the `Build` workflow replaces the DLLs in the `latest` release, which the README links to. It also uploads `versions.txt`, the list of versions that PluginManager checks. nightly.link was not used because it only serves zips.

## Testing

- Never open the game or test changes in it yourself. The user does the testing. If something can only be found out with the game running, ask the user to open it.
- There are no automated tests. After the user has tested, check `BepInEx/LogOutput.log`. The log is written with a delay, so the last lines can be missing while the game runs. If two copies of the game are open, the second one logs to `LogOutput.1.log`.

## Git

- Never add Claude as a contributor: no `Co-Authored-By` lines in commits and no "Generated with Claude Code" lines in pull requests.

## Environment

- BepInEx 6.0.0-be.577, IL2CPP, Unity 2020.3.21. This build uses **Unhollower** (`UnhollowerBaseLib`, `BepInEx.IL2CPP`), not the newer Il2CppInterop, so examples for current BepInEx 6 builds need adapting.
- Target framework is `netstandard2.1`.

## Inspecting the game's code

The game is compiled to native code, so there is no C# source to read. `BepInEx/unhollowed/Assembly-CSharp.dll` has the classes and signatures but no logic, which is only in `GameAssembly.dll`. `tools/Inspector` reads both. It needs the .NET 10 SDK and is not part of the solution, so build it separately:

```powershell
dotnet build tools/Inspector -c Release
$inspector = "tools/Inspector/bin/Release/net10.0/Inspector.exe"

& $inspector find "sprint"                      # classes, properties and methods matching a regex
& $inspector type PlayerInput                   # all members of a class
& $inspector dis PlayerInput "^NotFrozenInput$" # disassembly, with calls and strings named
& $inspector callers 17C0C90                    # who calls the method at this address (shown by dis)
& $inspector fields serverNameField             # field offsets of the class with this field
```

How to go about it:

1. `find` a word from the feature. Field names and many method names survived obfuscation, class names mostly didn't.
2. `type` the class it belongs to, to see what else it has.
3. `dis` the interesting methods. `[rcx+38h]` is a field of the object: look the offset up with `fields`. Arguments are in `rcx` (the object), `rdx`, `r8`, `r9`, then the stack.
4. Before patching, use `callers` to check that everything goes through that method. Calls through Unity events or virtual methods are not listed.

`?` in the output is a name that was lost to obfuscation. Obfuscated names like `Method_Private_Void_0` come from Unhollower.

## Gotchas

- Class names are obfuscated and can change with game updates. Find types by surviving member names (e.g. `SendClientPing`), never by names like `MonoBehaviourPublicInpabyInInInUnique`. Check with `find` that the names match only one class.
- Methods with `_PDM_` in the name are mostly unused decoy copies left by the obfuscator. Several contain slightly altered logic, so don't patch them or trust them as reference. The inspector hides them, except in `dis` and `callers`.
- When scanning all types, use plain reflection. `AccessTools.DeclaredMethod` logs a HarmonyX warning for every type that doesn't match.
- Harmony prefixes use positional arguments (`__0`), because the parameter names are not the originals.
- The game is stripped: a Unity method can compile fine but be missing at runtime. `Object.FindObjectsOfType(Type)` is missing, so use the `(Type, bool)` overload. `Canvas.set_renderMode` was also stripped, but works because Unhollower calls the engine directly for it.
- Prefer `AddComponent(Il2CppType.Of<T>())` over the generic version.
- Keep managed-only types out of the method signatures and fields of classes injected into IL2CPP, such as `Ticker` in SohIsGay.
- Compare Unity objects with `==`, not `is null`, so destroyed objects are detected.
- The game detects mods by itself: at launch it looks for a `BepInEx` or `mods` folder and for extra DLLs next to the exe, and stores the result in the misleadingly named `connectedToSteam`. Lobbies are then created with `AllMaps` set to `True`, and the server list only asks Steam for lobbies with the same value. Modded and unmodded players therefore don't see each other's lobbies in the list, whichever plugins are on. Joining by code or invite does not use this filter.

## AlwaysRun

- `Patches.cs`: the Harmony patches. `SettingsOption.cs`: the checkbox.
- `PlayerInput` passes the pressed keys to the player movement with `SetInput(movement, crouching, jumping, sprinting)`. The prefix sets `sprinting` to true.
- The checkbox is a copy of the "Hold to crouch" row, added when the settings menu starts. It is saved in the plugin's config, not in the game's save file.

## CopyProfileLink

- `Plugin.cs`: finds the window and patches it. `CopyButton.cs`: the button.
- The three dots call `ManagePlayer` on the player's row, which opens one window shared by all rows. It has `kickBtn`, `banBtn` and `muteText`, and keeps the player's Steam ID in its only `ulong` field.
- The button is a copy of the "Mute" one. A layout group places it, but the window has a fixed height and closes on clicks outside it, so the window is made taller.
- `Show` runs whenever the window opens or closes, and resets the text after "Copied!".

## CustomPing

- `Settings.cs`: `Enabled` and `Ping` entries, plus reloading when the file changes. `Patches.cs`: the Harmony patches. `PingField.cs`: the text field in the player list. `Ticker.cs`: injected MonoBehaviour that notices when typing ends.
- The box is a copy of the "Players" tab with a new `TMP_InputField` in it.
- The list is open while Tab is held. `PlayerInput.AlwaysInput` handles that key and the inventory slots, so it is skipped while typing. A release of Tab in that time is remembered, and the list closes when typing ends.
- `Update` of the chat (Enter) and the pause menu (Escape) are skipped too. Movement needs nothing, because the game already stops it while the list is open.

How ping works in the game:

1. The client pings the host and keeps recent round-trip times (`PingServer`, `AddPing`).
2. On a repeating timer it averages them and calls the static `SendClientPing(int)`. **This is what we patch.**
3. The host's `GetClientPing` stores the number for that client without validating it.
4. On another timer the host sends everyone's stored pings to the lobby (`SendPlayerPings`).
5. Each client's `PlayerPings` handler writes them to its player objects, and the Tab row's `SetPlayer` displays them.

Consequences:

- The custom ping is seen by the whole lobby, not only locally.
- It only changes the reported number, not real latency. The game's own debug overlay uses `GetPing` and still shows the real value.
- The timers run every 2 to 5 seconds, so a change takes a few seconds to appear.
- The methods calling `SendClientPing` have obfuscated names and decoy copies. Patch `SendClientPing` itself, not its callers.

## FpsCounter

- `Plugin.cs`: entry point and config (`FontSize`, read at launch). `Ticker.cs`: injected MonoBehaviour that counts frames and shows the average every 0.5 s. `Overlay.cs`: the text.
- The canvas is destroyed when the scene changes, even though its parent, BepInEx's own object, is not. `Show` then creates it again. That waits until the game shows a text, because the font is taken from it.
- The game has its own FPS text, but it is part of a debug overlay with frame time, ping and memory, so it is not used.

## PluginManager

- `PluginFile.cs`: finds plugins and enables or disables them. `PluginsTab.cs`: the tab. `Plugin.cs`: finds the settings classes and patches the menu.
- A plugin is disabled by renaming its DLL to `<name>.dll.disabled`, which BepInEx does not load. Windows allows renaming a loaded DLL (not overwriting it), but it only takes effect on the next start.
- Building a disabled plugin copies a new DLL next to the disabled one, which enables it again. After building everything, delete the new copy of plugins the user had disabled.
- The settings tabs are two matching arrays, `settingMenus` (pages) and `btns` (tab buttons), shown with `Select(index)`. The tab is added to the end of both.
- The page, tab button and rows are copies of the Controls page, the last tab and the "Hold to crouch" row. Never copy the "Reset save file" row: its button is wired up in the scene, so a copy would still reset the save.
- PluginManager has no checkbox for itself, because it could not be turned on again in game. Its version is in the update row.
- The menu exists twice, in the main menu and in the pause menu, with the same layout. Both get the tab.

Updates:

- `Updater.cs`: checks for and downloads updates. `Ticker.cs`: injected MonoBehaviour that lets the updater continue on the game's thread when a download is done.
- `versions.txt` in the `latest` release has the newest versions. Only plugins whose DLL name and GUID are both in it are updated, so plugins by others are left alone. The GUID of disabled plugins is not known, so they are only updated once enabled.
- A loaded DLL is renamed to `<name>.dll.replaced` and the new one put in its place. The old one is deleted on the next start.
- The update row is a copy of the "Move Forward" key binding row without its script.
- HTTPS works because BepInEx connects Mono to the game's own TLS, which checks certificates. That happens before plugins are loaded.

## SohIsGay

- `Plugin.cs`: entry point and config (`Text`, `FontSize`, read at launch).
- `StartMenu.cs`: finds the game's menu manager (by `menuUi` and `lobbyUi`) and reports whether the start screen is open.
- `Ticker.cs`: injected MonoBehaviour that refreshes the overlay every 0.2 s, and stops it after an error.
- `Overlay.cs`: creates the canvas, finds the buttons and lays out the text.

How it works:

- The text shows only while the menu manager's `menuUi` panel is active, so not in lobbies or matches.
- The overlay is a screen-space canvas on top of everything. It has no `GraphicRaycaster`, so it can't block clicks.
- Each refresh reads the screen rectangle of every active `Selectable` (buttons, inputs, sliders), then fills each row of the screen between them. Rectangles covering over 60% of the screen are treated as backdrops and ignored.
- The overlay belongs to the menu scene and is destroyed with it, so `Refresh` recreates it when needed.

## NewTagMod

- `Settings.cs`: config, reloaded each time the menu is filled in. `LobbyMenu.cs`: finds the menu classes and fills them in. `NonStop.cs`: non-stop mode. `Intro.cs`: skips the camera view at the start of a round. `TagDistance.cs`: tag distances in the chat. `Snowballs.cs`: blocks picking up snowballs. `Game.cs`: finds the game's classes. `Patches.cs`: when those run.

Lobby menu:

- The menu's enabled maps and modes are the `playableMaps` and `allPlayableGameModes` lists on two managers that live as long as the game. The "Maps & Modes" tab creates its checkboxes from them when first opened, so the lists are set before that.
- The first tab also sets them, because a lobby can be created without ever opening "Maps & Modes".
- Values are only filled in when the menu starts, so they can still be changed by hand before creating the lobby.
- The menu shows "Small" in map names as "(S)". The config uses the menu's names.
- Not called TagMod, because another plugin already has that name.

Non-stop mode (`[NonStop]` in the config), in lobbies the user hosts:

- The host decides everything and the other players follow its packets, so only the host needs the plugin.
- In the lobby, `GameModeWaiting.Update` starts the game `StartDelay` seconds after a second player has spawned. It first waits up to 10 seconds for anyone still loading the lobby: their request to enter it would count as having loaded the first map, so the host would not wait for them and would spawn them while they are still on the lobby map (spawn requests don't say which map they are for).
- A round starts frozen. The host refuses to spawn anyone after that countdown and makes them spectate, so it is only cut to `FreezeTime` once all playing clients have spawned.
- Each client closes its intro view by itself when little of the countdown is left. Going straight to Playing would skip that and leave the others stuck in the view, so the host first sends everyone the short countdown.
- `GameMode.modeState` goes Freeze, Playing, Ended, GameOver. When the timer runs out in Ended, `GameMode.Update` calls `NextGame`. In GameOver it calls `SendWinner` (win screen, 11 seconds, then `RestartLobby`), or `RestartLobby` directly if nobody won.
- Both are replaced with `StartGames`, which is what the lobby uses. With fewer than two players left, the lobby opens as usual to wait for someone.
- `StartGames` assumes it runs in the lobby. Elsewhere it leaves dead players and late joiners as spectators and counts only the living, so `StartGame` marks everyone as playing afterwards and `CountEveryone` corrects the count.
- Between rounds of one game, eliminated players and late joiners still spectate, as in the normal game.
- `SetGameModeTimer(seconds, state)` also changes the state when given the next one. -1 changes only the timer.

Intro view:

- The Continue button calls `StopCinematic`, which calls `InvokeStop` on the camera flight. The patch calls that on the flight's first `Update`, when the scene is ready. It is local and works in every lobby.

Tag distance:

- Hits are checked by the host, which then sends `TagPlayer(tagger, tagged)` to everyone. The first taggers of a round are sent with 0 as the tagger.
- `SendChatMessage(1, text)` on the host shows a message from the server to everyone, including the host.
- Distances use the positions the host sees, so with lag they can differ a little from what the tagger saw.

Snowballs:

- A pile asks the host for a snowball (`ServerInteract`), and the host hands it out with `ForceGiveWeapon(player, item, id)`. The patch skips that for the snowball in tag, so it works for everyone in the lobby. The tagger's stick goes through the same method.

Map loading:

- `NextGame` clears the loaded flag of every client, and the host keeps everyone on the loading screen until all playing clients have loaded or a timer runs out. Whoever is too late is eliminated. `StartGames` calls `NextGame`, so non-stop mode keeps this wait.

## UnlimitedFps

- `CurrentSettings.UpdateMaxFps(limit)` is the only place that sets `Application.targetFrameRate`. It runs with the saved limit at launch and whenever the slider changes. The postfix sets -1 (no limit) from 500 up, so lower limits still work.
- With VSync on, Unity ignores `targetFrameRate`, so the plugin has no effect.
