# RimMinder

![RimWorld 1.6 | 1.7](https://img.shields.io/badge/RimWorld-1.6%20%7C%201.7-informational) ![Harmony](https://img.shields.io/badge/requires-Harmony-informational) ![License: MIT](https://img.shields.io/badge/license-MIT-green)

A small plan / doing / done board for your colony, so you remember what you were working on between play sessions.

## Features

- **Plans board** on the bottom bar. Drag tickets between Plan, Doing and Done, reorder them, and resize the board.
- **Saved per colony**, inside your save file.
- **Age and deadlines.** Every ticket shows how many in-game days old it is. Optional deadlines turn yellow, then red, with a one-time message when overdue.
- **Reminder overlay.** A small see-through list of what you're doing, draggable anywhere. Toggle it from the bottom-right icons.
- **Optional links to the game** (hidden until you open "Link to game" on a ticket):
  - *Have items:* "Have 30 meals", with a live progress bar from your stockpiles.
  - *Since event:* days since the last raid, trader caravan, orbital trader or visitors. A ticket can move back to Doing every time it happens, for recurring chores like "repair walls after a raid".
- **Settings:** hide the bottom-bar button, set a hotkey, lock or reset the overlay, reset the board size.

## Requirements

- RimWorld 1.6 or 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077), loaded above RimMinder
- No DLC required; works with all of them

## Installation

- **Steam:** subscribe on the Workshop page *(link follows on release)*.
- **Manual:** download the latest [release](https://github.com/bverhage/RimMinder/releases), and unzip the `RimMinder` folder into `RimWorld/Mods`.

## Compatibility

- Safe to add to an existing save. Event timers start from the game's own history.
- Removing it from a save logs one harmless error on load about a missing component.
- Not tested with the Multiplayer mod.

## Note to translators

All text is in [`Languages/English/Keyed/RimMinder.xml`](RimMinder/Languages/English/Keyed/RimMinder.xml). Translations are welcome as pull requests or as separate language mods.

## Note to modders

RimMinder uses two Harmony postfixes:

- `RimWorld.PlaySettings.DoPlaySettingsGlobalControls`: adds the overlay toggle icon.
- `RimWorld.IncidentWorker.TryExecute`: records raids, traders and visitors on player home maps, for the "since event" timers.

## Building and testing

One project builds for either game version. `RimMinder/1.6/Assemblies/` and `RimMinder/1.7/Assemblies/` hold one `RimMinder.dll` each; game and Harmony DLLs are only referenced, never copied.

**RimWorld 1.7 (default).** RimWorld 1.7 runs on .NET 10, with the Unity API provided by the game's `UnityStubs.dll`. The project references the game's DLLs in `RimWorld.app/Contents/MacOS` and Harmony's `1.7/Assemblies/0Harmony.dll` from the Workshop. Needs the .NET SDK (10 or newer):

```
dotnet build -c Release Source/RimMinder
dotnet run tools/check-patch-targets.cs   # Harmony targets still match the postfixes
```

The defaults are the Steam paths on macOS. Elsewhere, pass `-p:RimWorldManaged=<folder with Assembly-CSharp.dll>` and `-p:HarmonyDll=<path to 1.7 0Harmony.dll>`.

**RimWorld 1.6** (Windows, Unity/Mono):

```
dotnet build -c Release Source/RimMinder -p:RimWorldVersion=1.6
```

The committed 1.6 DLL is the original 0.4.0 Windows build; RimMinder's code hasn't changed in a way that affects 1.6. `RimMinder/` is the mod exactly as the game loads it; `Source/` and `Tests/` stay outside it so they're never uploaded.

`tools/test-launch.cmd` (Windows, RimWorld 1.6) starts RimWorld with only Core, the DLCs, Harmony and RimMinder, using a separate save-data folder so your own mod list and saves aren't touched:

```
.\tools\test-launch.cmd                  # clean test colony to try things in
.\tools\test-launch.cmd -SelfTest -Quit  # automated in-game tests and screenshots
.\tools\test-launch.cmd -Screenshots "Save name"  # Steam screenshots of a save in .testdata/Saves
```

Test results go to `.testdata/SelfTest/`, Steam screenshots to `.testdata/Screenshots/`. Screenshot mode loads the save without saving over it.

## Changelog

- **0.5.0:** RimWorld 1.7 support (new `1.7/Assemblies` build for .NET 10). No gameplay changes; saves from 0.4.0 load as before.
- **0.4.0:** first public version (renamed from Colony Kanban).

## License

MIT, see [LICENSE](LICENSE).
