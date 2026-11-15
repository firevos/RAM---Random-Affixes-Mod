using HarmonyLib;

namespace WeaponAffixesProject.HarmonyPatches;

// RAM progression is not part of the held weapon's model or action setup.
[HarmonyPatch(typeof(ItemInventoryData), "get_NeedsRebuild")]
internal static class HeldItemProgressRebuild
{
    private static readonly string[] ProgressKeys =
    {
        WeaponUpgrades.KillsMetadataKey,
        WeaponUpgrades.UpgradesMetadataKey,
        WeaponUpgrades.TotalUpgradesMetadataKey,
        WeaponUpgrades.NextUpgradeMetadataKey,
        WeaponUpgrades.LastUpgradeMetadataKey,
        WeaponUpgrades.AscensionsMetadataKey
    };

    private static void Postfix(ItemInventoryData __instance, ItemValue ___physicalItemValue, ref bool __result)
    {
        if (!__result || !__instance.IsEquipped || !(__instance.holdingEntity is EntityPlayerLocal))
            return;

        ItemValue current = __instance.itemValue;
        if (current?.Metadata == null || ___physicalItemValue?.Metadata == null || ___physicalItemValue.IsEmpty())
            return;

        // Change only the temporary comparison copy; persisted item data stays untouched.
        ItemValue comparison = ___physicalItemValue.Clone();
        foreach (string key in ProgressKeys)
        {
            if (current.Metadata.TryGetValue(key, out TypedMetadataValue value))
                comparison.Metadata[key] = value;
            else
                comparison.Metadata.Remove(key);
        }

        if (current.EqualsExceptUseTimesAndMeta(comparison))
            __result = false;
    }
}
