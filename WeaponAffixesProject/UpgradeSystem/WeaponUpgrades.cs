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
        if (heldItem.ItemClass.HasAnyTags(AffixUtils.WeaponTag | AffixUtils.ToolTag))
            ApplyKillProgress(player, heldItem, killCount);
    }

    internal static bool ApplyKillProgress(EntityPlayerLocal player, ItemValue item, int killCount)
    {
        if (!item.TryGetMetadata(KillsMetadataKey, out float kills) ||
            !item.TryGetMetadata(UpgradesMetadataKey, out float upgrades) ||
            !item.TryGetMetadata(NextUpgradeMetadataKey, out float nextUpgrade) ||
            !item.TryGetMetadata(LastUpgradeMetadataKey, out float lastUpgrade))
            return false;

        kills += killCount;
        item.SetMetadata(KillsMetadataKey, kills);

        try
        {
            int killsToUpgrade = GetKillInterval(player);
            float requirement = GetNextKillRequirement(nextUpgrade, lastUpgrade, upgrades, killsToUpgrade);
            if (nextUpgrade == 0)
            {
                item.SetMetadata(NextUpgradeMetadataKey, requirement);
                return false;
            }
            if (requirement != nextUpgrade)
            {
                nextUpgrade = requirement;
                item.SetMetadata(NextUpgradeMetadataKey, nextUpgrade);
            }

            if (kills < nextUpgrade)
                return false;

            string affixName = string.Empty;
            int totalAffixes = AffixUtils.GetEffectiveMaxAffixes(player);
            int maxUpgrade = AffixUtils.ChallengeGroupIsCompleted(player, "ram basics") ? 6 : 4;
            if (!AffixSystem.CheckUpgradeUnlockAffix(item, ref affixName, totalAffixes, maxUpgrade, player))
                return false;

            float interval = killsToUpgrade * (upgrades + 2);
            bool unlocked = affixName.Contains("Common");
            string key = ArmorUpgrades.IsEligibleArmor(item)
                ? (unlocked ? "ttArmorAffixUnlock" : "ttArmorAffixUpgrade")
                : (unlocked ? "ttaffixunlock" : "ttaffixup");
            GameManager.ShowTooltip(player, string.Format(Localization.Get(key, false), upgrades + 1, interval, affixName, item.ItemClass.localizedName), string.Empty, "recipe_unlocked");
            RecordUpgrade(item, upgrades);
            item.SetMetadata(NextUpgradeMetadataKey, nextUpgrade + interval);
            item.SetMetadata(LastUpgradeMetadataKey, kills);
            return true;
        }
        catch (Exception e)
        {
            if (RamDebug.Enabled)
                Log.Out($"'{e}'");
        }
        return false;
    }

    internal static int GetKillInterval(EntityPlayer player) =>
        AffixUtils.GetAdjustedKillsToUpgrade(AffixUtils.GetProgressionLevel(player, "perkMagicSlayer"));

    internal static float GetNextKillRequirement(float nextUpgrade, float lastUpgrade, float upgrades, int killInterval)
    {
        float interval = killInterval * (upgrades + 1);
        if (nextUpgrade == 0)
            return interval;
        return nextUpgrade - lastUpgrade > interval ? lastUpgrade + interval : nextUpgrade;
    }

    internal static bool RecordTokenUpgrade(ItemValue item, EntityPlayer player)
    {
        if (ArmorUpgrades.IsEligibleArmor(item))
            ArmorUpgrades.InitializeProgress(item);
        if (!item.TryGetMetadata(UpgradesMetadataKey, out float upgrades) ||
            !item.TryGetMetadata(NextUpgradeMetadataKey, out float _) ||
            !item.TryGetMetadata(LastUpgradeMetadataKey, out float lastUpgrade))
            return false;

        int interval = GetKillInterval(player);
        RecordUpgrade(item, upgrades);
        item.SetMetadata(NextUpgradeMetadataKey, lastUpgrade + interval * (upgrades + 2));
        if (ArmorUpgrades.IsEligibleArmor(item))
            item.NotifyChanged();
        return true;
    }

    private static void RecordUpgrade(ItemValue item, float currentCycleUpgrades)
    {
        if (!item.TryGetMetadata(TotalUpgradesMetadataKey, out float totalUpgrades))
            totalUpgrades = currentCycleUpgrades;

        float newTotalUpgrades = totalUpgrades + 1;
        item.SetMetadata(UpgradesMetadataKey, currentCycleUpgrades + 1);
        item.SetMetadata(TotalUpgradesMetadataKey, newTotalUpgrades);

        if (newTotalUpgrades >= 15 && !ArmorUpgrades.IsEligibleArmor(item))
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

    internal static void ResetProgressForChaos(ItemValue item, EntityPlayer player)
    {
        ResetProgressValue(item, KillsMetadataKey, 0f);
        ResetProgressValue(item, UpgradesMetadataKey, 0f);
        ResetProgressValue(item, TotalUpgradesMetadataKey, 0f);
        ResetProgressValue(item, LastUpgradeMetadataKey, 0f);
        ResetProgressValue(item, NextUpgradeMetadataKey, GetKillInterval(player));
        ResetProgressValue(item, AscensionsMetadataKey, 0f);
        item.NotifyChanged();
    }

    private static void ResetProgressValue(ItemValue item, string key, float value)
    {
        // The game rejects updates when a saved metadata value has a different type.
        // A Chaos reroll must replace progression data with fresh float values.
        item.RemoveMetaData(key);
        item.SetMetadata(key, value);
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
