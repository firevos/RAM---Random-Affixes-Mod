using System;
using Challenges;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class AffixProgression
{
    internal const string MagicFind = "perkMagicFind";
    internal const string MagicSlayer = "perkMagicSlayer";

    internal static int GetConfiguredMaxAffixes() =>
        Math.Max(1, Math.Min(AffixUtils.MaxSlots, RamSandboxOptions.GetMaxAffixesValue()));

    internal static int GetNaturalMythicChallengeRequirement() =>
        GetNaturalMythicChallengeRequirement(GetConfiguredMaxAffixes());

    internal static int GetNaturalMythicChallengeRequirement(int maxAffixes) =>
        Math.Max(1, Math.Min(5, maxAffixes));

    internal static int GetEffectiveMaxAffixes(EntityPlayer player) =>
        GetEffectiveMaxAffixes(player, out _);

    internal static int GetEffectiveMaxAffixes(EntityPlayer player, out bool advancedCompleted)
    {
        int maxAffixes = GetConfiguredMaxAffixes();
        advancedCompleted = ChallengeGroupIsCompleted(player, "ram advanced");
        if (!advancedCompleted)
            maxAffixes--;
        if (GetProgressionLevel(player, MagicSlayer) < 5)
            maxAffixes--;
        return Math.Max(1, maxAffixes);
    }

    internal static int GetProgressionLevel(EntityPlayer player, string progressionName)
    {
        try
        {
            if (player?.Progression != null)
            {
                return player.Progression.GetProgressionValue(progressionName).level;
            }
        }
        catch (Exception arg)
        {
            if (RamDebug.Enabled)
                Log.Out($"Can't find progression value '{progressionName}': '{arg}'");
        }
        return 0;
    }

    internal static int GetAdjustedKillsToUpgrade(int magicSlayerLevel)
    {
        int baseKills = Math.Max(1, RamSandboxOptions.GetKillsToUpgradeValue());
        int reductionPercent = Math.Max(0, Math.Min(25, magicSlayerLevel * 5));
        return Math.Max(1, (baseKills * (100 - reductionPercent) + 99) / 100);
    }

    internal static bool ChallengeGroupIsCompleted(EntityPlayer player, string groupName)
    {
        var groups = player?.challengeJournal?.CompleteChallengeGroupsForMinEvents;
        if (groups == null)
            return false;

        foreach (ChallengeGroup group in groups)
            if (group.Name == groupName)
                return true;
        return false;
    }
}
