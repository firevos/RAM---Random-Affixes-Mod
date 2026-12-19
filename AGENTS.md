# 7 Days to Die mod development

## Required tests

These instructions apply specifically to **7 Days to Die** development in this repository. Do not apply this game-testing workflow to unrelated projects or applications.

For every new affix and every update to 7 Days to Die mod behavior or configuration, run relevant tests in an **actual, isolated game instance** before declaring the work complete. This includes XML-only changes. Build success, XML validation, compatibility checks, probability calculations, and tests with mocked game APIs are useful checks, but they do not establish that an affix works in the game.

- Reproduce a reported bug before changing its implementation whenever possible.
- Test the final candidate, including its XML, DLL, and relevant assets. Verify from the startup log which mod files the game actually loaded.
- Compare a baseline without the affix against the equipped affix. Test the normal mod slots and the dedicated affix slots whenever both are supported.
- Verify the affected quality values, installation restrictions, stacking behavior, and relevant edge cases. Temporary Godlike test values must agree with their descriptions; restore intended values when requested.
- Exercise the real entry point: for loot, test the full container as well as an individual loot group; for combat, test the relevant damage/event path. Inspecting an intermediate multiplier alone is insufficient.
- Use fixed random seeds and a suitable sample size for random effects. Prefer deterministic boundary assertions when available. For example, a 20% token roll with +1000% must succeed every time if the container has space.
- For loot bonuses, verify chance versus quantity, stack overflow, available container slots, and repeated rolls. Check that unrelated loot and relative token rarities remain correct.
- Record the fixture, equipped modifiers, expected result, measured result, and log location. Report the scope of the test accurately: headless runtime tests do not verify UI appearance or every multiplayer scenario.
- If a runtime test cannot run, explain the concrete blocker and what remains unverified. Do not claim a gameplay fix was verified from static checks alone.

Documentation-only changes do not require starting the game.

## Local paths and preliminary checks

Current game installation:

```powershell
$gameDir = 'D:\SteamLibrary\steamapps\common\7 Days To Die'
```

The main project is `WeaponAffixesProject/WeaponAffixesProject/WeaponAffixesProject.csproj`. The distributable mod is `zzRandomAffixesMod`.

Run the relevant build and existing compatibility checker:

```powershell
dotnet build WeaponAffixesProject/WeaponAffixesProject/WeaponAffixesProject.csproj --no-restore -v minimal
& WeaponAffixesProject/Tools/Verify-GameCompatibility.ps1
```

The checker defaults to the built DLL and repository mod configuration. Pass `-GameDir`, `-ModDll`, or `-ModConfig` when testing a different candidate. Also validate affected XML, localization, and icon references.

## Preparing an isolated runtime test

1. Create a test directory under `WeaponAffixesProject/tmp/<test-name>`. Keep its save, user data, probe DLL, and results there. Never run automated probes against the user's actual save.
2. Build a small, separate .NET Framework 4.8 (`net48`) probe DLL implementing `IModApi`. Reference the installed game's `Assembly-CSharp.dll`, `LogLibrary.dll`, `UnityEngine.dll`, and `UnityEngine.CoreModule.dll`; add `0Harmony.dll` or other assemblies only if needed. Set `Private=false` for game references so they are not shipped with the probe. Do not put the probe source inside the main project's compile tree.
3. Give the probe a `ModInfo.xml` and put it in `<test-root>/userdata/Mods/<probe-name>`. Register a handler using `ModEvents.GameStartDone.RegisterHandler`. Handlers take `ref ModEvents.SGameStartDoneData`.
4. In that handler, create controlled fixtures, make assertions, write explicit PASS/FAIL results to an absolute file path under the test directory, and request `SdtdConsole.Instance.ExecuteSync("shutdown", null)` in `finally`. Catch and record exceptions as failures. A COMPLETE marker or exit code 0 alone is not a pass.
5. When an equipped player is needed, a working fixture is `EntityFactory.CreateEntity(EntityClass.FromString("playerMale"), new UnityEngine.Vector3(0, 100, 0))`, cast to `EntityPlayer`. Use actual item classes and modifiers. Equip armor with `player.equipment.SetSlotItem(...)`. Initialize `player.MinEventContext.ItemValue` to a valid held item before evaluating effects or loot; an uninitialized synthetic player's context can cause unrelated progression requirements to throw. Destroy the synthetic entity when finished.
6. For dedicated affix slots, use `ResizeCosmeticMods` and `SetCosmeticMod`. For normal mod slots, populate `ItemValue.modifications` and call `NotifyChanged`. Inspect **both** arrays when diagnosing saved equipment; listing cosmetic mods alone does not establish that an item lacks the affix.
7. Copy the game's `serverconfig.xml` into the test directory and set these properties:
   - `UserDataFolder`: absolute `<test-root>/userdata` path.
   - `GameWorld`: `Navezgane`, or another already installed world.
   - `GameName`: a unique test save name.
   - `ServerIP`: `127.0.0.1`; `ServerVisibility`: `0`.
   - `ServerPort`: an unused test port, for example `39180`.
   - `EACEnabled`: `false`; `ServerAllowCrossplay`: `false`.
   - `TelnetEnabled`: `false`, unless specifically needed for the test.
8. Ensure the intended candidate mod is loaded. The game also loads the installation's legacy `Mods` directory: changing `UserDataFolder` isolates saves, but does **not** by itself isolate all loaded mods. Check the startup log for duplicate mods, assembly paths, and XML errors. The successful token tests used the candidate in the installed game's `Mods/zzRandomAffixesMod` and kept the diagnostic probe only in the isolated user-data directory. Keep temporary diagnostic code out of the shipped mod.

The existing local example is `WeaponAffixesProject/tmp/token-runtime-probe/Probe.cs` with `Probe.csproj`, `serverconfig.xml`, `runtime.log`, and `probe-results.txt`. It demonstrates actual engine tests of both modifier-slot types and full T5 loot containers. It is a temporary diagnostic fixture, not a general test suite: adapt or recreate it for the current change, remove hardcoded saved-player paths, and add assertions. Do not depend on temporary files surviving a fresh checkout.

## Running the game test

Build the probe and copy its DLL into its isolated mod directory. Then run the game executable directly, with a hidden window:

```powershell
$testRoot = (Resolve-Path 'WeaponAffixesProject/tmp/<test-name>').Path
$arguments = @(
    '-dedicated', '-batchmode', '-nographics',
    ('-configfile="' + (Join-Path $testRoot 'serverconfig.xml') + '"'),
    '-logfile', ('"' + (Join-Path $testRoot 'runtime.log') + '"')
)
$testProcess = Start-Process `
    -FilePath (Join-Path $gameDir '7DaysToDie.exe') `
    -WorkingDirectory $gameDir `
    -ArgumentList $arguments `
    -WindowStyle Hidden -PassThru
$testProcess.WaitForExit()
$testProcess.ExitCode
```

- Pass Unity's `-logfile` and its path as **separate arguments**. The previously attempted `-logfile="..."` form did not produce the expected log.
- Do not add `-quit`; let the probe shut down after its assertions.
- Keep the launcher command/session alive until the game exits. Use the execution tool's yielded session and poll it while sharing progress; do not block communication for the full startup/test duration.
- Inspect the explicit test results and `runtime.log`, including mod-loading paths and managed exceptions. Unsupported headless shader messages can occur with `-nographics`; they are not evidence of an affix failure.
- Add a reasonable timeout/watchdog. If startup or the test hangs, stop only the process started for this test and report the failure. Never stop the user's separate game instance.

When diagnosing a user's save, read a **copy** of the needed files. For saved item IDs, also copy the corresponding `itemmappings.nim` into the isolated save before startup and verify that the mappings match. `PlayerDataFile.Load` and `StreamUtils.FromBlob(...equipmentData...)` can inspect copied equipment in the engine without writing to the original save. Avoid retaining or exposing unrelated player data.

After relevant checks pass, copy the candidate into the live game mod folder when the user has requested deployment, and verify copied files by hash. Keep the evidence for the tested candidate; if behavior or configuration changes again, rerun the affected runtime tests.
