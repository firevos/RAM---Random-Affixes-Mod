# RAM — Random Affixes Mod

These instructions apply throughout this repository. Use unit tests and the applicable build and compatibility checks for routine verification. Use the optional 7 Days to Die runtime workflow only when the user explicitly requests in-game testing.

## Before changing anything

1. Read the request, check `git status --short` and inspect the relevant diff. Preserve existing work, including untracked files and moves. Keep edits focused on the requested feature or fix.
2. Read the closest existing implementation and trace its callers through C#, Harmony, XML, localization and assets as applicable. Search for an existing helper before adding another implementation.
3. Identify what must stay the same. Preserve balance, progression, saved items, inventory costs, challenge events, UI behavior and compatibility unless the request calls for a change. Flag unrelated issues separately.
4. Verify assumptions about game behavior against the **installed version**. Inspect the relevant methods in `7DaysToDie_Data/Managed/Assembly-CSharp.dll` and the vanilla definitions in `Data/Config`. The installed `Mods/0_TFP_Harmony/Mono.Cecil.dll` can read signatures and method bodies. Check overloads, parameter names, static versus instance methods, side effects and event order.

## Ticket workflow

- When starting work on a ticket, move it to `in progress` in the ticket tracker.
- When implementation is complete and ready for verification, move the ticket to `testing`.

## Where changes belong

Organize by feature under `WeaponAffixesProject/`. Keep the root for `BuffMod.cs` and the project file. Put feature-specific Harmony patches alongside the feature. Keep shared hooks thin and delegate gameplay rules to the owning feature.

| Folder | Responsibility |
| --- | --- |
| `Affixes/` | Individual effects, sets and shared affix logic. Use `AffixPool` for eligibility and exclusions, `AffixRarity` for weights, `AffixSystem` for installation and upgrades, and `AffixUtils` for shared identification and lookup. |
| `Affixes/Bleeding/`, `Affixes/Fire/`, `Affixes/Frost/` and `Affixes/Lightning/` | Related affix implementations, shared timers, visuals and feature-specific patches. |
| `Affixes/Loot/` | Equipment and Chaos rolls in `AffixLootRolls`, quantity, token abundance, location bonuses and loot-related set effects. |
| `Tokens/` | Inventory actions. Reuse `AffixToken` for payment and `AffixAssembly` for selection, extraction and assembly-window refresh. |
| `Combining/` | Merge previews, selection, transfer rules, costs and combine-window patches. |
| `RamBench/` | Storage scans, sources, filtering, sorting, paging and bench actions. Keep scans separate from display controllers. |
| `UpgradeSystem/` | Caps and perk requirements in `AffixProgression`, kill tracking, upgrade cycles, `EquipmentAscension` and the kill-counter display. |
| `Challenges/` | Challenge objectives, milestones and shared `ChallengeEvents`. |
| `Journal/` | RAM Journal entry selection and display. Add page keys and localized titles and bodies through XUi configuration and localization. |
| `Settings/` | Sandbox option definitions, registration and dynamic localization tokens. |
| `HarmonyPatches/` | Shared game entry points such as combat, death and ammunition. |
| `UI/` and `Infrastructure/` | Shared item controls in `UI/`. Game compatibility helpers and diagnostics in `Infrastructure/`. |
| `Tools/` and `tmp/` | Reusable development checks in `Tools/`. Isolated probes, saves, logs and scratch output in ignored `tmp/`. |

Keep the main mod's configuration and assets in `zzRandomAffixesMod/`. Keep optional vanilla-bonus changes in `zzRAMRemoveVanillaBonuses/`. Icon tooling lives in `Helper Scripts/` and shares `tier_icons.py`. Update the README and this guide when paths or workflows change.

## New affix icons

- When a ticket requests a new affix and an icon, use the existing icons in `OriginalIcons/` as style references. Create a 160×160 PNG with a fully white (`#FFFFFF`) design on a transparent background.
- Name the original `ui_{affix_name}_1.png` and save it in `C:\Users\thoma\Documents\Github\RAM---Random-Affixes-Mod\OriginalIcons`.
- Use `Helper Scripts/make_all_tier_icons.py` to generate all seven rarity variants (`_1` through `_7`). Pass a temporary input folder containing only the new source icon and `zzRandomAffixesMod/UIAtlases/ItemIconAtlas/` as the output folder. Reference the generated icons in the corresponding affix tiers in `Config/item_modifiers.xml`.

## Code quality and performance

- Target .NET Framework 4.8 and the game's Unity/Mono runtime. Use modern C# supported by the project, four-space indentation, descriptive names, guard clauses and file-scoped namespaces where appropriate. Preserve global namespaces required by XUi.
- Give each class a clear responsibility. Keep UI controllers focused on presentation and input. Extract shared rules when callers would otherwise duplicate them. Avoid speculative abstractions, unrelated formatting changes and catch-all utility files.
- Use named constants for shared IDs, limits and metadata keys. Comment non-obvious game constraints and compatibility decisions. Remove obsolete paths, temporary logging and unused imports from touched code.
- Prefer direct game APIs where available. Keep Harmony patches narrowly targeted. Preserve vanilla checks and unrelated behavior. Scope temporary overrides to the relevant operation and restore state in `finally`.
- Keep per-frame updates, combat callbacks and loot rolls inexpensive. Avoid repeated registration, reflection, stack traces, full scans, unnecessary cloning and intermediate collections. Register settings at lifecycle events. Read current values without rebuilding the options UI.
- Keep caches and event subscriptions tied to their owner. Account for world reloads, changed equipment and closed windows. Measure performance claims on comparable workloads.

## Gameplay and compatibility rules

- For every new implementation, first check the installed game's existing effects, buffs, item modifiers and related game APIs, as well as existing mod helpers, for behavior that can be reused or combined to build the affix or feature. Prefer reuse when it meets the requirements, and use custom code for behavior the existing mechanisms cannot express.
- For every new affix or feature, prioritize an XML-only implementation when the game's XML effects and configuration can express the behavior. Implement as much as XML supports, and add C# or Harmony patches only for behavior that requires runtime logic XML cannot provide. Keep XML and code responsibilities complementary and avoid applying the same effect twice.
- For a new affix, first check whether existing XML effects express the behavior. Put custom C# in `Affixes/Affix<Name>.cs` or the relevant feature subfolder. Reuse the game's event path and existing hooks. Avoid applying the same bonus in both XML and C#.
- Keep `Config/item_modifiers.xml`, `Config/Localization.csv`, icons and any affected buffs, sets, loot or challenges synchronized. Match existing ID and tier conventions. Check installable and blocked tags, set membership, values, units and descriptions for every affected tier. `ItemTags` and `ModifierTags` have different purposes.
- Preserve the distinction between ordinary modifiers (`modifications`) and dedicated affixes (`cosmeticMods`). Handle null, empty and sparse slots. Use game setters or the existing compatibility helpers and notify the game after direct changes.
- Keep normal tiers 1–6, Godlike tier 7 and zero-based tier indices distinct. Preserve duplicate-family exclusions, stacking rules, fallback order, random draw order and probability boundaries during refactors. Compare seeded outcomes as well as aggregate rates.
- Keep inventory changes consistent. Revalidate the source and capacity before moving items, charge only for successful actions, preserve sibling modifiers, and fire each intended challenge event once. Refresh affected UI after the change.
- Treat XML controller names, namespaces, assembly names, Harmony targets, item IDs, localization keys, sandbox IDs and saved metadata keys as compatibility contracts. If a change requires renaming one, update all references and address existing saves explicitly.

## Testing delegation

- **Delegate only new implementations and major changes.** Examples include a new affix, set, feature or tool, a substantial refactor, or a change that significantly affects shared gameplay rules, progression, inventory transactions or save compatibility. Judge the requested work by its impact. An XML-only feature qualifies, and unrelated changes already in the working tree do not count.
- **Handle small changes directly without spawning Luna.** Examples include typos, localization, icon swaps, layout tweaks, routine value adjustments, minor bug fixes and small cleanups. The implementation agent owns the applicable checks, packaging and deployment. Run focused unit tests and validation checks for the affected files and behavior as applicable.

### Handoff for new implementations and major changes

- Use a single testing sub-agent via `spawn_agent` with `model="gpt-6-luna"` and `fork_turns="none"`. Batch all related changes and checks into one handoff.
- The implementation agent must complete the requested source and configuration changes, review its diff, and preserve any pre-change candidate or fixture needed for a baseline test. Luna owns the builds, compatibility checks and unit tests.
- Give the testing sub-agent the original request, repository path, changed files, expected behavior, relevant baseline or reproduction steps, and any deployment restrictions. Instruct it to read this guide, perform the applicable checks below, and own verification and deployment through completion. Tell it that it is the testing agent so it does not delegate the tests again.
- List the required unit test cases and expected outcomes in the handoff. Include this instruction explicitly because Luna starts without the parent conversation.

  > Run the relevant unit tests against the final candidate, adding focused regression tests where needed. Use mocks, stubs or controlled fixtures for game dependencies, and validate affected configuration and assets. Do not launch 7DaysToDie.exe or run in-game probes. Retain the unit test results and report any behavior that requires runtime verification separately.

- After successfully spawning Luna, the implementation agent immediately ends its turn with a brief implementation summary and pending testing status. Do not call `wait_agent`, poll the sub-agent, wait passively, or keep the parent turn open. Allow Luna to continue independently.
- Luna builds and unit tests the candidate. Fix recoverable build and test setup problems and rerun affected checks. If blocked, record the attempted step, exact error or restriction, recovery attempts and unrun test cases.
- Luna retains the evidence and reports each required test case as `PASS`, `FAIL` or `BLOCKED`, with expected and actual results, test commands, candidate hashes, result paths, remaining checks and packaging/deployment status.
- Luna independently reads the test results and checks coverage against the handoff before finishing. Missing assertions cannot count as a pass. Retry recoverable failures and return the complete report as the final answer without waiting for the parent or another user message.
- Luna owns packaging and live deployment as mandatory completion steps. Resolve recoverable test, build and deployment problems within the requested scope and rerun affected checks. Only leave deployment pending for a genuine unresolved failure or an explicit user instruction to skip deployment. Verify any suspected game API or permission failure against the installed game's behavior before treating it as a blocker.

## Build and compatibility checks

Run from the repository root. The current installation and project paths are

```powershell
$gameDir = 'D:\SteamLibrary\steamapps\common\7 Days To Die'
$project = '.\WeaponAffixesProject\WeaponAffixesProject.csproj'
$checker = '.\WeaponAffixesProject\Tools\Verify-GameCompatibility.ps1'
dotnet build $project --no-restore -v minimal "-p:GameDir=$gameDir"
& $checker -GameDir $gameDir
```

If restore data is missing or stale, run `dotnet restore $project` and retry. Resolve new warnings and errors. The checker defaults to `WeaponAffixesProject/bin/Debug/WeaponAffixesProject.dll` and `zzRandomAffixesMod/Config`. Pass `-ModDll` and `-ModConfig` to check a different candidate. When the optional add-on changes, also run

```powershell
& $checker -GameDir $gameDir -ModConfig (Resolve-Path '.\zzRAMRemoveVanillaBonuses\Config').Path
```

Validate affected XML against the installed game, including patch order and overlapping XPath selectors. Check localization for duplicate or missing keys, format placeholders and valid CSV columns. Resolve icon references against the appropriate atlas.

## Required unit tests

For every new affix and every update to 7 Days to Die mod behavior or configuration, the agent responsible for verification runs relevant unit tests and the applicable build and compatibility checks. For XML-only changes, use automated configuration assertions and validation. Reuse existing test infrastructure where available and add focused tests in a separate test project when necessary. Use mocked game APIs or controlled fixtures for dependencies that require Unity. In-game testing is optional and is never part of Luna's handoff or a routine deployment prerequisite.

- For refactors affecting runtime code, capture the original behavior where practical. Run the same fixtures against the final candidate and investigate unexpected differences. Focus on the affected paths and shared callers.
- For inventory or bench changes, test actions with valid inputs, missing costs, full inventory and changed source slots using controlled fixtures as applicable. Check item counts, costs, selection, ordering and progression before and after each operation.
- Reproduce a reported bug against the pre-change candidate whenever possible, then run the same reproduction against the final candidate.
- Test the final candidate's logic and validate its XML, DLL and relevant assets.
- Compare a baseline without the affix against the equipped affix. Test the normal mod slots and the dedicated affix slots whenever both are supported.
- Verify the affected quality values, installation restrictions, stacking behavior, and relevant edge cases. Temporary Godlike test values must agree with their descriptions; restore intended values when requested.
- Exercise the affected production methods directly where practical. For loot, cover container and individual loot group behavior. For combat, cover damage calculation and event handling with mocked dependencies as needed.
- Use fixed random seeds and a suitable sample size for random effects. Prefer deterministic boundary assertions when available. For example, a 20% token roll with +1000% must succeed every time if the container has space.
- For loot bonuses, verify chance versus quantity, stack overflow, available container slots, and repeated rolls. Check that unrelated loot and relative token rarities remain correct.
- Record the fixture, equipped modifiers where applicable, expected result, actual result and test result location. Report the scope of unit and configuration tests accurately, including any integration behavior that remains unverified in-game.
- If a required unit test cannot run, explain the concrete blocker and what remains unverified.

For documentation-only changes, review the edits directly without delegation. For standalone tooling changes, the agent responsible for verification tests the affected commands on temporary inputs and compares outputs. If the generated files change the shipped mod, validate those files against the applicable configuration and asset checks.

## Optional isolated runtime testing

Only use this workflow when the user explicitly requests an in-game test. The implementation agent handles that work directly outside the delegated unit testing workflow.

### Preparing an isolated runtime test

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
8. Copy `zzRandomAffixesMod` into `<test-root>/userdata/Mods/` and put the candidate DLL in that copy. Include the optional add-on when relevant. Keep the probe in its own mod folder. The game also scans the installation's legacy `Mods` directory. Confirm from the startup log that the isolated candidate loaded, inspect duplicate warnings and XML errors, and compare the loaded files' hashes with the candidate. Leave the live installation untouched during testing.

Use the dedicated server below for server-side logic. For XUi, local inventory, held items or callbacks requiring `EntityPlayerLocal`, use an isolated offline client instead. Replace `-dedicated` with `-skipintro`, start the isolated world from the probe, and run player-dependent assertions after `ModEvents.PlayerSpawnedInWorld` reports a local player. Allow any deferred game updates to finish before checking results. Keep the same isolation, shutdown and timeout safeguards.

If present, `WeaponAffixesProject/tmp/refactor-test/Probe.cs` illustrates the offline client approach. Temporary probes are machine-local examples. Inspect and adapt them to the task, remove any hardcoded saved-player paths, and recreate them if absent. For reproducible rolls, seed the existing generator in the isolated probe without replacing a static readonly random instance or changing production code.

### Running the game test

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
if (!$testProcess.WaitForExit(200000)) {
    if (!$testProcess.HasExited) { $testProcess.Kill() }
    throw "Isolated game timed out. Inspect $testRoot\runtime.log"
}
$testProcess.ExitCode
```

- Pass Unity's `-logfile` and its path as **separate arguments**. The previously attempted `-logfile="..."` form did not produce the expected log.
- Do not add `-quit`; let the probe shut down after its assertions.
- Keep the launcher command/session alive until the game exits. Use the execution tool's yielded session and poll it while sharing progress; do not block communication for the full startup/test duration.
- Inspect the explicit test results and `runtime.log`, including mod-loading paths and managed exceptions. Unsupported headless shader messages can occur with `-nographics`; they are not evidence of an affix failure.
- Add a reasonable timeout/watchdog. If startup or the test hangs, stop only the process started for this test and report the failure. Never stop the user's separate game instance.

When diagnosing a user's save, read a **copy** of the needed files. For saved item IDs, also copy the corresponding `itemmappings.nim` into the isolated save before startup and verify that the mappings match. `PlayerDataFile.Load` and `StreamUtils.FromBlob(...equipmentData...)` can inspect copied equipment in the engine without writing to the original save. Avoid retaining or exposing unrelated player data.

## Before handing back the work

- Review `git status --short`, `git diff` and `git diff --check` before handing back the work. For delegated tasks, the implementation agent reviews before handoff and Luna repeats the review after verification. Inspect new files as well as tracked edits. Confirm that file moves preserved references and no probe code, saves, logs, build directories or unrelated generated assets entered the package.
- When updating the distributable after C# changes, copy the **exact tested DLL** to `zzRandomAffixesMod/WeaponAffixesProject.dll`. Compare SHA-256 hashes with `Get-FileHash`. Keep evidence for that candidate. If the DLL, configuration or relevant assets change again, rerun the affected checks before shipping.
- **Always deploy game updates to the live game's `Mods` folder after the relevant checks pass.** Building or updating the repository distributable alone does not complete the task. This applies to C#, XML, localization, assets and delegated changes. The agent responsible for verification also owns deployment, retries recoverable copy failures and verifies deployed files by hash. No additional confirmation is needed unless the user explicitly requests skipping deployment or the environment requires authorization. In-game verification is optional and its absence does not prevent deployment. Do not commit, push or publish unless requested.
- Summarize the main changes, why they matter, any intentional behavior changes and what was verified. Include relevant results, log locations, remaining limitations and whether the repository package or live installation changed.
