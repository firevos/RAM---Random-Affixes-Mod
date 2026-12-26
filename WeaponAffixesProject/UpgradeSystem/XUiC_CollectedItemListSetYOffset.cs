using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(XUiC_CollectedItemList), nameof(XUiC_CollectedItemList.SetYOffset))]
public static class XUiC_CollectedItemListSetYOffset
{
    public static void Prefix(ref int _yOffset)
    {
        if (!XUiC_ActiveItemKillsUpgrades.ShowKillCounter)
            return;

        var held = GameManager.Instance?.myEntityPlayerLocal?.inventory?.holdingItemItemValue;
        if (held == null || held.IsEmpty() || AffixUtils.HasFixedAffixes(held))
            return;

        if (held.TryGetMetadata(WeaponUpgrades.KillsMetadataKey, out float _) ||
            held.TryGetMetadata(WeaponUpgrades.UpgradesMetadataKey, out float _))
            _yOffset += XUiC_ActiveItemKillsUpgrades.HudHeight;
    }
}
