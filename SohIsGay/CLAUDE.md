# SohIsGay

Joke BepInEx plugin for Crab Game that fills the start menu with "soh is gay" text, leaving the buttons uncovered. Local only: nothing is sent to other players. Sister project of CustomPing (`../CustomPing`) and NoMuck (`../NoMuck`).

## Build

```powershell
dotnet build -c Release
```

- The build also copies `SohIsGay.dll` into the game's `BepInEx/plugins`. Close the game first, or the DLL is locked and the copy fails.
- If the game is installed elsewhere, add `-p:GameDir="D:/path/to/Crab Game"`.
- There are no automated tests. Check changes in game and in `BepInEx/LogOutput.log`.

## Environment

- BepInEx 6.0.0-be.577, IL2CPP, Unity 2020.3.21, `netstandard2.1`. This build uses **Unhollower**, not the newer Il2CppInterop.

## Files

- `Plugin.cs`: entry point and config (`Text`, `FontSize`, read at launch from `BepInEx/config/SohIsGay.cfg`).
- `StartMenu.cs`: finds the game's menu manager and reports whether the start screen is open.
- `Ticker.cs`: injected MonoBehaviour that refreshes the overlay every 0.2 s, and stops it after an error.
- `Overlay.cs`: creates the canvas, finds the buttons and lays out the text.

## How it works

- The text shows only while the menu manager's `menuUi` panel is active, so not in lobbies or matches.
- The overlay is a screen-space canvas on top of everything. It has no `GraphicRaycaster`, so it can't block clicks.
- Each refresh reads the screen rectangle of every active `Selectable` (buttons, inputs, sliders), then fills each row of the screen between them. Rectangles covering over 60% of the screen are treated as backdrops and ignored.
- The overlay belongs to the menu scene and is destroyed with it, so `Refresh` recreates it when needed.

## Gotchas

- Class names are obfuscated and can change with game updates. Find types by surviving member names (`menuUi`, `lobbyUi`).
- The game is stripped: a Unity method can compile fine but be missing at runtime. `Object.FindObjectsOfType(Type)` is missing, so use the `(Type, bool)` overload.
- `Canvas.set_renderMode` was also stripped, but works because Unhollower calls the engine directly for it.
- Prefer `AddComponent(Il2CppType.Of<T>())` over the generic version.
- Keep managed-only types out of `Ticker`'s method signatures and fields, since it is injected into IL2CPP.
- Compare Unity objects with `==`, not `is null`, so destroyed objects are detected.
