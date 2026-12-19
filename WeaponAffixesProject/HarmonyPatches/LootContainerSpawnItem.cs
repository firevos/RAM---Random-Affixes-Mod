using System.Collections.Generic;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(LootContainer), "SpawnItem")]
public static class LootContainerSpawnItem
{
	private static void Postfix(LootContainer __instance, List<ItemStack> spawnedItems, EntityPlayer player)
	{
		LootContainerTokenAbundance.AddGlobalTokenRoll(__instance, spawnedItems, player);
		LootContainerTokenAbundance.ScaleTokenStacks(spawnedItems);
		AffixSystem.ApplyAffixToLootCheck(spawnedItems, player);
		LegendaryLootChallengeTracking.CheckNaturalMythicItems(spawnedItems);
	}
}
