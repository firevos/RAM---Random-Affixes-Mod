using System.Collections.Generic;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(LootContainer), nameof(LootContainer.Spawn))]
internal static class LootGoblinSetBonus
{
    private static void Prefix(int _maxItems, out int __state)
    {
        // Spawn passes its maxItems argument by reference as the remaining slot count.
        __state = _maxItems;
    }

    private static void Postfix(LootContainer __instance, GameRandom random, int __state,
        EntityPlayer player, List<ItemStack> __result)
    {
        // Strong, boss and plague are the vanilla blue, red and gold bags.
        if (__instance.Name != "zPackStrong" && __instance.Name != "zPackBoss" && __instance.Name != "zPackPlague")
            return;

        // Re-evaluate the equipped gear at the actual loot roll so changing
        // equipment just before opening a bag cannot use a stale buff.
        if (AffixSets.IsActive(player, AffixSets.LootGoblin))
            LootContainerTokenAbundance.EnsureGuaranteedToken(random, __result, __state);
    }
}
