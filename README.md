# RAM - Random Affixes Mod
Source code of Random Affixes Mod
<url>https://www.nexusmods.com/7daystodie/mods/9567</url>

RAM - Learn By Doing Returns compatability patch: https://www.nexusmods.com/7daystodie/mods/9741

Affix spreadsheet: https://docs.google.com/spreadsheets/d/1bol2v9wR3KDTzAHu1WobCh9627bJD_zLFkj-CdZWhZ0

## Development

The [C# project](WeaponAffixesProject/WeaponAffixesProject.csproj) targets .NET Framework 4.8 and references the installed game's assemblies. [BuffMod.cs](WeaponAffixesProject/BuffMod.cs) registers Harmony patches, affix sets and sandbox options.

| Folder under `WeaponAffixesProject` | What belongs there |
| --- | --- |
| `Affixes` | Individual effects, sets, buff matching, tier weights, eligible modifiers and installation |
| `Affixes/Loot` | Loot quantity, token rolls, the Loot Goblin guarantee and location bonuses |
| `HarmonyPatches` | Shared game hooks for combat, death, ammunition and quality |
| `Tokens` | Inventory actions, token costs and assembly-window updates |
| `Combining` | Merge previews, slot selection, transfer costs and combine-window patches |
| `RamBench` | Storage scanning, affix sources, search, sorting and bench actions |
| `UpgradeSystem` | Weapon progression, saved metadata and kill-counter display |
| `Challenges` | Challenge events, objective descriptions and equipment or loot milestones |
| `Settings` | Sandbox options and dynamic localization values |
| `UI` and `Infrastructure` | Shared item controls, game compatibility helpers and diagnostics |

Keep feature-specific patches with the feature. Keep controller names and namespaces in sync with [the XUi configuration](zzRandomAffixesMod/Config/XUi_InGame/windows.xml). New affixes also need entries in [item_modifiers.xml](zzRandomAffixesMod/Config/item_modifiers.xml), [Localization.csv](zzRandomAffixesMod/Config/Localization.csv) and the appropriate icon atlas.

Run these commands from the repository root. Replace the game path if needed.

```powershell
$gameDir = 'D:\SteamLibrary\steamapps\common\7 Days To Die'
dotnet build WeaponAffixesProject/WeaponAffixesProject.csproj "-p:GameDir=$gameDir"
& ./WeaponAffixesProject/Tools/Verify-GameCompatibility.ps1 -GameDir $gameDir
```

The checker resolves compiled game references, checks Harmony targets and XML controllers, and matches patch paths against the installed game's XML. Follow [the isolated runtime instructions](AGENTS.md) to verify gameplay. The build writes to `WeaponAffixesProject/bin/Debug`. The distributable DLL and assets live in [zzRandomAffixesMod](zzRandomAffixesMod).
