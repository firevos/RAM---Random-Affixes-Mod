# RAM - Random Affixes Mod
Source code of Random Affixes Mod
<url>https://www.nexusmods.com/7daystodie/mods/9567</url>

RAM - Learn By Doing Returns compatability patch: https://www.nexusmods.com/7daystodie/mods/9741

Affix spreadsheet: https://docs.google.com/spreadsheets/d/1bol2v9wR3KDTzAHu1WobCh9627bJD_zLFkj-CdZWhZ0

## Source layout

The mod targets .NET Framework 4.8. [WeaponAffixesProject](WeaponAffixesProject/) contains the C# source. The game loads the DLL and configuration from [zzRandomAffixesMod](zzRandomAffixesMod/). The optional [vanilla bonus add-on](zzRAMRemoveVanillaBonuses/) is separate.

| Area | Where to start |
| --- | --- |
| Affix effects | [Affixes](WeaponAffixesProject/Affixes/) groups related effects under [Bleeding](WeaponAffixesProject/Affixes/Bleeding/), [Fire](WeaponAffixesProject/Affixes/Fire/), [Frost](WeaponAffixesProject/Affixes/Frost/) and [Lightning](WeaponAffixesProject/Affixes/Lightning/). Each family owns its game hooks and timers. |
| Rolls and installation | [Affixes/Loot](WeaponAffixesProject/Affixes/Loot/) handles loot and Chaos rolls. `AffixPool` selects eligible families, `AffixRarity` weights tiers, and `AffixSystem` installs and upgrades modifiers. |
| Progression | [UpgradeSystem](WeaponAffixesProject/UpgradeSystem/) owns caps, kill progress, ascension and the HUD. [Challenges](WeaponAffixesProject/Challenges/) tracks milestones and sends events to the game. |
| Item actions | [Tokens](WeaponAffixesProject/Tokens/) handles payment and assembly. [Combining](WeaponAffixesProject/Combining/) and [RamBench](WeaponAffixesProject/RamBench/) own their respective actions and windows. [UI](WeaponAffixesProject/UI/) contains shared preview controls. |
| Integration | [HarmonyPatches](WeaponAffixesProject/HarmonyPatches/) contains shared game hooks. [Settings](WeaponAffixesProject/Settings/) registers sandbox options and text substitutions. [Journal](WeaponAffixesProject/Journal/) displays the RAM guide. |

Keep XML controller names and namespaces stable when moving files. The project automatically includes C# files under its feature folders and excludes local experiments in `WeaponAffixesProject/tmp/`.

## Spawn uniques for testing

Open the in-game console with F1. Run `ramunique list` to see the available uniques and their item IDs. Enter `ramunique Cold Snap` or `ramunique meleeWpnSledgeT3SteelSledgehammerUnique` to drop the unique at your position with its normal loot quality and fixed affixes already installed. Jonah's Poop Knife spawns at quality 1, and all other uniques at quality 7.

## Verification

The implementation agent verifies small changes directly. For new implementations and major changes, it hands verification to Luna and ends its turn immediately. See [AGENTS.md](AGENTS.md#testing-delegation) for the workflow.
