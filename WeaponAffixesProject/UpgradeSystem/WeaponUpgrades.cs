using System;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class WeaponUpgrades
{
    internal const string KillsMetadataKey = "kills";
    internal const string UpgradesMetadataKey = "upgrades";
    internal const string TotalUpgradesMetadataKey = "totalUpgrades";
    internal const string NextUpgradeMetadataKey = "nextUpgrade";
    internal const string LastUpgradeMetadataKey = "lastUpgrade";
    internal const string AscensionsMetadataKey = "ascensions";

    internal static void OnEntityDeathWeaponUpgrades(EntityPlayerLocal player, ItemValue heldItem, int killCount)
    {
        if (!heldItem.ItemClass.HasAnyTags(AffixUtils.WeaponTag | AffixUtils.ToolTag) ||
            !heldItem.TryGetMetadata(KillsMetadataKey, out float kills) ||
            !heldItem.TryGetMetadata(UpgradesMetadataKey, out float upgrades) ||
            !heldItem.TryGetMetadata(NextUpgradeMetadataKey, out float nextUpgrade) ||
            !heldItem.TryGetMetadata(LastUpgradeMetadataKey, out float lastUpgrade))
            return;

        kills += killCount;
        heldItem.SetMetadata(KillsMetadataKey, kills);

        try
        {
            int killsToUpgrade = GetKillInterval(player);
            if (nextUpgrade == 0)
            {
                heldItem.SetMetadata(NextUpgradeMetadataKey, killsToUpgrade * (upgrades + 1));
                return;
            }
            if (nextUpgrade - lastUpgrade > killsToUpgrade * (upgrades + 1))
            {
                nextUpgrade = lastUpgrade + killsToUpgrade * (upgrades + 1);
                heldItem.SetMetadata(NextUpgradeMetadataKey, nextUpgrade);
            }

            if (kills < nextUpgrade)
                return;

            string affixName = string.Empty;
            int totalAffixes = AffixUtils.GetEffectiveMaxAffixes(player);
            int maxUpgrade = AffixUtils.ChallengeGroupIsCompleted(player, "ram basics") ? 6 : 4;
            if (!AffixSystem.CheckUpgradeUnlockAffix(heldItem, ref affixName, totalAffixes, maxUpgrade, player))
                return;

            float interval = killsToUpgrade * (upgrades + 2);
            string key = affixName.Contains("Common") ? "ttaffixunlock" : "ttaffixup";
            GameManager.ShowTooltip(player, string.Format(Localization.Get(key, false), upgrades + 1, interval, affixName), string.Empty, "read_skillbook_final");
            RecordUpgrade(heldItem, upgrades);
            heldItem.SetMetadata(NextUpgradeMetadataKey, nextUpgrade + interval);
            heldItem.SetMetadata(LastUpgradeMetadataKey, kills);
        }
        catch (Exception e)
        {
            if (RamDebug.Enabled)
                Log.Out($"'{e}'");
        }
    }

    private static int GetKillInterval(EntityPlayer player) =>
        AffixUtils.GetAdjustedKillsToUpgrade(AffixUtils.GetProgressionLevel(player, "perkMagicSlayer"));

    internal static bool RecordTokenUpgrade(ItemValue item, EntityPlayer player)
    {
        if (!item.TryGetMetadata(UpgradesMetadataKey, out float upgrades) ||
            !item.TryGetMetadata(NextUpgradeMetadataKey, out float _) ||
            !item.TryGetMetadata(LastUpgradeMetadataKey, out float lastUpgrade))
            return false;

        int interval = GetKillInterval(player);
        RecordUpgrade(item, upgrades);
        item.SetMetadata(NextUpgradeMetadataKey, lastUpgrade + interval * (upgrades + 2));
        return true;
    }

    private static void RecordUpgrade(ItemValue item, float currentCycleUpgrades)
    {
        if (!item.TryGetMetadata(TotalUpgradesMetadataKey, out float totalUpgrades))
            totalUpgrades = currentCycleUpgrades;

        float newTotalUpgrades = totalUpgrades + 1;
        item.SetMetadata(UpgradesMetadataKey, currentCycleUpgrades + 1);
        item.SetMetadata(TotalUpgradesMetadataKey, newTotalUpgrades);

        if (newTotalUpgrades >= 15)
            ChallengeEvents.UsedItem("affixModEntityDamageBase3");
    }

    internal static float GetTotalUpgrades(ItemValue item)
    {
        if (item == null)
            return 0;
        if (item.TryGetMetadata(TotalUpgradesMetadataKey, out float totalUpgrades))
            return totalUpgrades;
        return item.TryGetMetadata(UpgradesMetadataKey, out float upgrades) ? upgrades : 0;
    }

    internal static void ResetUpgradeCycleForAscension(ItemValue item, EntityPlayer player)
    {
        item.SetMetadata(TotalUpgradesMetadataKey, GetTotalUpgrades(item));
        item.SetMetadata(KillsMetadataKey, 0f);
        item.SetMetadata(UpgradesMetadataKey, 0f);
        item.SetMetadata(LastUpgradeMetadataKey, 0f);
        item.SetMetadata(NextUpgradeMetadataKey, (float)GetKillInterval(player));
    }

    internal static void SetYOffset(ref int _yOffset)
    {
        if (!IsKillcounterVisible()) return;

        var lp = GameManager.Instance?.myEntityPlayerLocal;
        if (lp == null) return;

        ItemValue held = lp.inventory?.holdingItemItemValue;
        if (held == null || held.IsEmpty()) return;

        bool hasKills = held.TryGetMetadata(KillsMetadataKey, out float _);
        bool hasUpg = held.TryGetMetadata(UpgradesMetadataKey, out float _);

        if (hasKills || hasUpg) _yOffset += 46;
    }

    internal static bool IsKillcounterVisible()
    {
        return RamSandboxOptions.GetToggleKillcounterValue() != 0;
    }
}
