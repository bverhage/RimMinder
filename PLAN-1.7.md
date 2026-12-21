# Plan: RimMinder on RimWorld 1.7 (Mac)

Status: done 2026-12-21. Built, installed, confirmed in-game by Billy, released as v0.5.0. Owner: Billy. Scope: make RimMinder 0.4.0 build and load on RimWorld 1.7 (1.7.5041) and install it on Billy's Mac. Keep 1.6 working.

## 1. Facts this plan rests on (checked on this Mac, not assumed)

| What | Finding | How checked |
|---|---|---|
| Game | RimWorld 1.7.5041 rev1065, Steam build 27448281, updated by Steam 2026-12-21 17:14 | `Version.txt`, `appmanifest_294100.acf` |
| Runtime | On the Mac, 1.7 runs on **.NET 10 (CoreCLR, "Waylith" engine)**, not Unity/Mono. `RimWorld.runtimeconfig.json` redirects `UnityEngine*` and `Unity.*` assembly names to `UnityStubs.dll` | runtimeconfig, `RimWorld.deps.json` |
| Game DLLs | `RimWorld.app/Contents/MacOS/` (not `Resources/Data/Managed`): `Assembly-CSharp.dll`, `UnityStubs.dll`, `Waylith*.dll`, all `.NETCoreApp,Version=v10.0` | `ls`, TargetFramework attribute strings |
| What other 1.7 mods ship | Almost all `1.7/Assemblies/*.dll` target **net10.0** and reference `UnityEngine` + `UnityStubs` (Common Sense, VEF, Harmony's own HarmonyMod…). A few net472/net48 DLLs still load through the name redirect (Holsters, Aging Visuals) | regex over 40 Workshop DLLs |
| Harmony on 1.7 | Workshop Harmony mod 3.0.5.0, `1.7/Assemblies/0Harmony.dll` (net10.0) | its About.xml / folder |
| Current mod | `RimMinder/1.6/Assemblies/RimMinder.dll`, net472, built on Windows against `RimWorldWin64_Data/Managed`. `LoadFolders.xml` only has `<v1.6>`; `supportedVersions` only 1.6 | repo |
| Old Colony Kanban data | Only `mod_test`, `New Arrivals8`, `Autosave-3` saves contain `ColonyKanban.KanbanGameComponent`, holding 4 test tickets. Billy: RimMinder replaces Colony Kanban, no migration. packageId stays `theB52.RimMinder` | save XML (read-only), Billy's answers |
| Toolchain | Homebrew `dotnet` formula (SDK 11.0.101), approved by Billy; recorded in `~/mac-setup` Brewfile + INVENTORY | Billy's answer |

API used by RimMinder that could have moved in 1.7 (the compiler is the real check, see §4): `MainTabWindow` (`RequestedTabSize`, `windowRect`), `MainButtonDef.buttonVisible`, `MainTabsRoot.ToggleTab/SetCurrentTab`, `GameComponent` (`GameComponentTick/OnGUI/FinalizeInit`), `WindowStack.ImmediateWindow`, `WorldRendererUtility.WorldRendered`, `UIRoot.screenshotMode.FiltersCurrentEvent`, `StoryState.lastFireTicks/LastThreatBigTick`, `ResourceCounter.GetCount/GetCountIn`, `ThingDef.CountAsResource`, `KeyBindingDef.KeyDownEvent`, `TexButton.Reveal/Collapse/CloseXSmall`, `TexUI.WinExpandWidget`, `Dialog_MessageBox.CreateConfirmation(…, destructive)`, `UI.MousePositionOnUIInverted`, and the two Harmony targets `PlaySettings.DoPlaySettingsGlobalControls(WidgetRow, bool)` and `IncidentWorker.TryExecute(IncidentParms)`.

## 2. Design

### 2.1 Folder layout (one mod, both versions)
```
RimMinder/
  About/About.xml            supportedVersions 1.6 + 1.7, modVersion 0.5.0
  LoadFolders.xml            <v1.6> / + 1.6 ; <v1.7> / + 1.7
  1.6/Assemblies/RimMinder.dll   unchanged (Windows build, kept byte-for-byte)
  1.7/Assemblies/RimMinder.dll   new, net10.0, built on the Mac
  Defs/ Languages/ Textures/     shared, unchanged
```
Why keep 1.6: the old DLL is known-good there, and dropping it gains nothing. It is not rebuilt (no 1.6 game DLLs on this Mac), so it stays exactly as committed.

### 2.2 Build: a property switch, not a second project
A `RimWorldVersion` property (default `1.7`), shared by both projects through `Source/Directory.Build.props` (+ `Directory.Build.targets` for the clear error checks):

| | 1.6 (Windows, as before) | 1.7 (default) |
|---|---|---|
| TargetFramework | net472 | net10.0 |
| Game DLLs | `$(RimWorldManaged)` = `…\RimWorldWin64_Data\Managed` | `$(RimWorldDir)/RimWorld.app/Contents/MacOS`, default `$(HOME)/Library/Application Support/Steam/steamapps/common/RimWorld` (overridable with `-p:RimWorldDir=…`) |
| References | Assembly-CSharp + UnityEngine.* modules + Lib.Harmony.Ref 2.3.6 (NuGet) | Assembly-CSharp, UnityStubs, `0Harmony.dll` from the Workshop Harmony mod `1.7/Assemblies` (overridable `HarmonyDll`) |
| Output | `RimMinder/1.6/Assemblies/` | `RimMinder/1.7/Assemblies/` |

All game/Harmony references are `Private=false`, so **only `RimMinder.dll` lands in Assemblies** (no copied game DLLs, no Harmony copy: the Harmony mod provides it). `DebugType none`, `GenerateAssemblyInfo false` as before; `Nullable` off; `ImplicitUsings` off so the code stays identical for both targets. A build target fails early with a clear message if `Assembly-CSharp.dll` is not found.

`RimMinder.SelfTest.csproj` uses the same switch (output `Tests/RimMinder.SelfTest/1.7/Assemblies/`, git-ignored like 1.6).

### 2.3 Code changes
Minimum needed: fix only what the 1.7 compiler or the 1.7 game rejects. Expected candidates and rule:
- If a 1.7 API was renamed/moved, prefer a fix that compiles for both versions; only if that's impossible, wrap the difference in `#if RIMWORLD_1_7` (the csproj defines that symbol for the 1.7 build). Each change gets a one-line comment saying what 1.7 changed.
- No behaviour changes, no new features, no new Harmony patches, no network/file/process code. Settings and save format (`tickets`, `nextId`, `lastEventTicks`, Ticket fields) stay identical, so 1.6 saves load in 1.7.
- If a Harmony target method no longer exists or changed signature, the patch must not crash mod loading: change the target to the 1.7 method, and verify the patch applied (see §4 step 4).

### 2.4 Metadata and docs
- `About.xml`: `<li>1.7</li>` added, `modVersion` 0.5.0. Same in `Tests/RimMinder.SelfTest/About/About.xml`.
- `LoadFolders.xml`: add `<v1.7>`.
- README: badge 1.6 + 1.7, Requirements, "Building and testing" (Mac command + Windows/1.6 command), note that the 1.6 DLL is the original Windows build.
- `CHANGELOG` section in README (0.5.0: RimWorld 1.7 support).
- `.gitignore`: `Tests/*/1.7/Assemblies/`.

### 2.5 Install on Billy's Mac
GitHub stays untouched until Billy says push (so "Install from URL" would still fetch 0.4.0). Instead:
1. Commit first (the 1.7 DLL is committed, like the 1.6 one), then `git archive --format=zip -o <scratch>/RimMinder-0.5.0.zip HEAD RimMinder`: the zip holds exactly the committed `RimMinder/` folder, nothing from `Source/`, `Tests/` or `obj/`.
2. Upload it through the mod manager (`python3 run.py`, "Install zip" → `/api/install-zip`). The app runs `rwmm.inspect` before unpacking; show Billy the findings; RimWorld must be closed.
3. Enable it in the app's load order after Harmony, save through the app (backup is automatic). **Known gap:** there is no `ModsConfig.xml` on this Mac yet (`~/Library/Application Support/RimWorld/` has only `Saves`; 1.7 has not been started here, and the 1.7 crash path suggests its data folder may be `…/Ludeon Studios/RimWorld by Ludeon Studios/`). If the app can't save the list, Billy enables RimMinder in the game's own Mods menu (after Harmony) and the config location goes to the mod-manager session as a follow-up. I don't create or move config files by hand.
4. Mod manager docs: `docs/MOD-LOG.md` entry (version, source = local build of commit `<sha>`, DLL SHA-256, safety result), `docs/WISHLIST.md` (Colony Kanban → replaced by RimMinder, installed), `docs/HISTORY.md` (RimMinder on 1.7, the Mac runtime finding).

## 3. Security

| Risk | Handling |
|---|---|
| New tool on the Mac (dotnet) | Homebrew formula, approved by Billy, recorded in `~/mac-setup` (Brewfile + INVENTORY), committed there; only my two lines, not the unrelated `.gitconfig` change |
| NuGet packages at build | 1.7 build uses **no NuGet packages** except the SDK's own Microsoft reference pack (`Microsoft.NETCore.App.Ref` 10.x from nuget.org, Microsoft-signed). Verify with `obj/project.assets.json` that nothing else was restored |
| Shipping someone else's binaries | `Private=false` on every reference; check `1.7/Assemblies` holds only `RimMinder.dll` |
| What the DLL can do | Diff review: no new `System.Net`, `System.Diagnostics.Process`, file IO, reflection-emit or P/Invoke in RimMinder. `python3 -m rwmm.inspect -v --json RimMinder/` must show no high/medium findings beyond Harmony usage; record the SHA-256 |
| Installing | Only via the app (safety check, refuses while RimWorld runs, backups); never by hand into `Mods/`, never editing `ModsConfig.xml` by hand |
| Self-test dev mod | Never installed in Billy's real setup. It only acts with `-rimminder-selftest`. Running it on the Mac is optional and needs Billy's OK (§4 step 5) |
| Real folders | Saves are read-only (already done). No `-savedatafolder` tricks against his real config |
| GitHub | No push, no release without Billy's OK |

## 4. Verification ("works" = builds and loads in the game)

| # | Check | Pass when |
|---|---|---|
| 1 | `dotnet build -c Release Source/RimMinder` (1.7) | 0 errors; warnings listed and each explained or fixed. Also check `using HarmonyLib` resolves against Harmony 3.0.5 (major version jump from 2.x) |
| 2 | `dotnet build -c Release Source/RimMinder.SelfTest` (1.7) | 0 errors (proves the test mod still compiles against 1.7) |
| 3 | Output check | `RimMinder/1.7/Assemblies/` = only `RimMinder.dll`; its TargetFramework string is `.NETCoreApp,Version=v10.0`; references `Assembly-CSharp`, `UnityStubs` (or `UnityEngine`), `0Harmony`; 1.6 DLL unchanged (`git diff --stat` shows no change to it) |
| 4 | Harmony target check | The compiler only proves the method *names* exist (`nameof`). Harmony also needs the postfix parameter names to match the target's (`row`, `worldView`, `parms`) and `__result` needs a non-void return. New file-based tool `tools/check-patch-targets.cs` (`dotnet run tools/check-patch-targets.cs`, uses only `System.Reflection.Metadata` from the SDK, never runs game code) reads 1.7 `Assembly-CSharp.dll` and fails unless `PlaySettings.DoPlaySettingsGlobalControls` has parameters `(WidgetRow row, bool worldView)` and `IncidentWorker.TryExecute` has `(IncidentParms parms)` returning `bool`. Exit code 0 = pass |
| 5 | Automated in-game self-test | **Not done in this round.** It would need a Mac port of `tools/test-launch.ps1` and would place the dev mod in Billy's real `Mods/` folder, against the mod-manager rules. Listed as a follow-up; the manual check (row 8) replaces it |
| 6 | Safety check | `rwmm.inspect` on the built folder and on the install zip: no high findings |
| 7 | Install | App reports installed; `Mods/RimMinder/About/About.xml` shows 0.5.0; app's scanner lists it without problems |
| 8 | In-game, by Billy (exact list below) | Billy confirms, or knows exactly what to check |

**Billy's in-game check (≈5 minutes):**
1. Start RimWorld. Mod list: Harmony above RimMinder, both enabled; no red "incompatible version" mark on RimMinder.
2. Load any save (or start a quick colony). Bottom bar: the clipboard **Plans** button opens the board.
3. "+ New ticket" → title → Enter. Drag it Plan → Doing. The see-through reminder appears top-right.
4. Bottom-right play-settings icons: the clipboard toggle hides/shows the reminder (proves the `PlaySettings` Harmony patch).
5. Save, reload: the ticket is still there.
6. Optional: dev mode → Debug actions → Incidents → Raid; a "since last raid" ticket's timer resets (proves the `IncidentWorker` patch).
7. Log (dev mode → debug log, or `Player.log`): no red lines mentioning RimMinder. Removing old Colony Kanban from saves logs one harmless "could not find class ColonyKanban.KanbanGameComponent" error when loading mod_test / New Arrivals8 / Autosave-3; that is expected.

## 5. Grading

Plan graded on completeness, security, feasibility/clarity, testability; code on security, works (verified), code quality. Each ≥ 9/10, at most 10 rounds per phase. Grades and what changed per round are recorded in §6.

## 6. Grade log
| Phase | Round | Completeness | Security | Feasibility/clarity | Testability | Changes |
|---|---|---|---|---|---|---|
| Plan | 1 | 7 | 9 | 8 | 7 | — |
| Plan | 2 | 9 | 9 | 9 | 9 | Harmony parameter-name check (tool), self-test explicitly out of scope with reason, ModsConfig.xml gap and fallback, zip made from the commit, Harmony 3 namespace check |

### Code grades

| Round | Security | Works (verified) | Code quality | Changes / evidence |
|---|---|---|---|---|
| 1 | 9 | 8 | 8 | Build OK first try; one warning (Harmony 3 obsoletes `PatchAll()`). Version switch duplicated in both csproj files |
| 2 | 9 | 9* | 9 | `PatchAll(typeof(RimMinderMod).Assembly)` (same behaviour on Harmony 2). Shared `Directory.Build.props/targets`; clean rebuild gives a byte-identical DLL. Early error for a wrong `RimWorldVersion` |

Evidence for round 2:
- `dotnet build` of RimMinder and RimMinder.SelfTest for 1.7: 0 errors, 0 warnings.
- `RimMinder/1.7/Assemblies/` = only `RimMinder.dll` (SHA-256 `6796d7596f5c8293c450663813f7c5d0db634c3dffdd8d8d340ad18daac0e690`), `.NETCoreApp,Version=v10.0`, references System.Runtime/Collections/Linq 10.0 (all in the game's MacOS folder), Assembly-CSharp 1.7.9846, UnityStubs, 0Harmony 3.0.
- `tools/check-patch-targets.cs`: both Harmony targets match (and fails with exit 1/2 against a wrong/missing DLL).
- Restore pulled only Microsoft.NETCore.App.Ref and Microsoft.AspNetCore.App.Ref 10.0.16 (SDK ref packs, not shipped); `project.assets.json` has no libraries.
- `python3 -m rwmm.inspect -v RimMinder/`: clean, no findings.
- No code change touches files, network, processes or reflection; save and settings format unchanged.
- 1.6: the committed DLL is untouched; a 1.6 build could not be run here (no 1.6 game DLLs), only its error path.

\* "Works" here covers build and static checks. Loading in the game is not verified by me; it's Billy's check in §4.
