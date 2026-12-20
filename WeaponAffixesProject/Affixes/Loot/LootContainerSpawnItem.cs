using System.Collections.Generic;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(LootContainer), "SpawnItem")]
public static class LootContainerSpawnItem
{
    private static void Postfix(List<ItemStack> spawnedItems, EntityPlayer player)
    {
        LootContainerTokenAbundance.AddGlobalTokenRoll(spawnedItems, player);
        LootContainerTokenAbundance.ScaleTokenStacks(spawnedItems);
        AffixSystem.ApplyAffixToLootCheck(spawnedItems, player);
        LegendaryLootChallengeTracking.CheckNaturalMythicItems(spawnedItems);
    }
}
