using System;
using System.Collections.Generic;
using Challenges;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class AffixUtils
{
    internal static readonly Random rng = new();

    internal static readonly FastTags<TagGroup.Global> AffixTag = FastTags<TagGroup.Global>.GetTag("affix_mod");

    internal static readonly FastTags<TagGroup.Global> UniqueAffixTag = FastTags<TagGroup.Global>.GetTag("unique_affix_mod");

    internal static readonly FastTags<TagGroup.Global> WeaponTag = FastTags<TagGroup.Global>.GetTag("weapon");

    internal static readonly FastTags<TagGroup.Global> ArmorTag = FastTags<TagGroup.Global>.GetTag("armor");

    internal static readonly FastTags<TagGroup.Global> ToolTag = FastTags<TagGroup.Global>.GetTag("tool");

    private static readonly FastTags<TagGroup.Global> BleedWeaponTags = FastTags<TagGroup.Global>.Parse("tool,melee");

    internal const int MaxNormallyObtainableAffixTier = 6;

    internal const int MaxRecognizedAffixTier = 7;

    internal const int UnlockRollThreshold = 67;
    internal const int MaxSlots = 10;

    internal static int GetConfiguredMaxAffixes() =>
        Math.Max(1, Math.Min(MaxSlots, RamSandboxOptions.GetMaxAffixesValue()));

    internal static int GetNaturalMythicChallengeRequirement() =>
        GetNaturalMythicChallengeRequirement(GetConfiguredMaxAffixes());

    internal static int GetNaturalMythicChallengeRequirement(int maxAffixes) =>
        Math.Max(1, Math.Min(5, maxAffixes));

    internal static int GetEffectiveMaxAffixes(EntityPlayer player)
    {
        int maxAffixes = GetConfiguredMaxAffixes();
        if (!ChallengeGroupIsCompleted(player, "ram advanced"))
        {
            maxAffixes--;
        }
        if (GetProgressionLevel(player, "perkMagicSlayer") < 5)
        {
            maxAffixes--;
        }
        return (maxAffixes < 1) ? 1 : maxAffixes;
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

    internal static bool IsEquipment(ItemClass item) =>
        item != null && item.HasAnyTags(WeaponTag | ArmorTag | ToolTag);

    internal static bool IsAffixMod(ItemClass itemClass)
    {
        if (itemClass == null)
            return false;

        // Modifier tags describe installation conflicts, while ItemTags include XML membership tags.
        var tags = AffixTag | UniqueAffixTag;
        return IsAffixName(itemClass.Name) || itemClass.HasAnyTags(tags) ||
            itemClass is ItemClassModifier modifier &&
            (modifier.ModifierTags.Test_AnySet(tags) || modifier.ItemTags.Test_AnySet(tags));
    }

    internal static bool IsGodlikeAffix(ItemClass itemClass) =>
        IsAffixMod(itemClass) && TryGetAffixTierIndex(itemClass.Name, out int index) && index + 1 == MaxRecognizedAffixTier;

    private static bool IsAffixName(string itemClassName)
    {
        return !string.IsNullOrEmpty(itemClassName) &&
            (itemClassName.StartsWith("affixMod", StringComparison.Ordinal) ||
             itemClassName.StartsWith("uniqueAffixMod", StringComparison.Ordinal));
    }

    private static bool Matches(ItemClass item, FastTags<TagGroup.Global> tag, string key)
    {
        if (!IsAffixMod(item))
            return false;
        if (item.HasAnyTags(tag))
            return true;

        // Most identifiers are alphanumeric. Only normalize older names with separators.
        string name = NormalizeAffixLookupText(item.Name);
        return name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 ||
            (key == "bringdown" && name.IndexOf("bringitdown", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static string NormalizeAffixLookupText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsLetterOrDigit(text[i]))
                continue;

            char[] result = text.ToCharArray();
            int count = i;
            for (int j = i + 1; j < text.Length; j++)
                if (char.IsLetterOrDigit(text[j]))
                    result[count++] = text[j];
            return new string(result, 0, count);
        }
        return text;
    }

    internal static bool TryGetAffixTierIndex(string affixName, out int tierIndex)
    {
        tierIndex = -1;
        if (string.IsNullOrEmpty(affixName))
        {
            return false;
        }
        char tierChar = affixName[affixName.Length - 1];
        if (tierChar < '1' || tierChar > '7')
        {
            return false;
        }
        tierIndex = tierChar - '1';
        return true;
    }

    internal static string GetAffixBaseName(string affixName)
    {
        return TryGetAffixTierIndex(affixName, out int tierIndex) ? affixName.Substring(0, affixName.Length - 1) : affixName;
    }

    internal static bool ChallengeGroupIsCompleted(EntityPlayer player, string groupName)
    {
        if (player?.challengeJournal?.CompleteChallengeGroupsForMinEvents == null)
        {
            return false;
        }
        foreach (ChallengeGroup group in player.challengeJournal.CompleteChallengeGroupsForMinEvents)
        {
            if (group.Name == groupName)
            {
                return true;
            }
        }
        return false;
    }

    internal static int CountAffixesAtTier(ItemValue[] mods, int tier, bool includeHigher = false)
    {
        if (mods == null)
            return 0;

        int count = 0;
        foreach (var mod in mods)
        {
            if (mod == null || mod.IsEmpty() || !IsAffixMod(mod.ItemClass) ||
                !TryGetAffixTierIndex(mod.ItemClass.Name, out int index))
                continue;

            if (index + 1 == tier || includeHigher && index + 1 > tier)
                count++;
        }
        return count;
    }

    internal static List<int> GetAllAffixesFromItem(ItemValue item, string tagName)
    {
        var tiers = new List<int>();
        AddTiers(item, FastTags<TagGroup.Global>.GetTag(tagName), NormalizeAffixLookupText(tagName), tiers);
        return tiers;
    }

    internal static ItemValue GetBleedSourceItem(EntityBuffs buffs, int instigatorId, string instigatorItemName)
    {
        if (buffs.parent == null || instigatorId == buffs.parent.entityId ||
            buffs.parent.world?.GetEntity(instigatorId) is not EntityPlayer player)
            return null;

        ItemValue item = player.inventory?.holdingItemItemValue;
        if (item == null || item.IsEmpty() || !item.ItemClass.ItemTags.Test_AnySet(BleedWeaponTags) ||
            (!string.IsNullOrEmpty(instigatorItemName) &&
             !string.Equals(item.ItemClass.Name, instigatorItemName, StringComparison.OrdinalIgnoreCase)))
            return null;

        return item;
    }

    internal static List<int> GetAllAffixesFromArmor(EntityPlayer player, string tagName)
    {
        var tiers = new List<int>();
        var equipment = player?.equipment;
        if (equipment == null)
            return tiers;

        var tag = FastTags<TagGroup.Global>.GetTag(tagName);
        string key = NormalizeAffixLookupText(tagName);
        for (int i = 0; i < equipment.GetSlotCount(); i++)
            AddTiers(equipment.GetSlotItem(i), tag, key, tiers);
        return tiers;
    }

    private static void AddTiers(ItemValue item, FastTags<TagGroup.Global> tag, string key, List<int> tiers)
    {
        if (item == null)
            return;
        Collect(item.cosmeticMods);
        Collect(item.modifications);

        void Collect(ItemValue[] mods)
        {
            if (mods == null)
                return;
            foreach (var mod in mods)
            {
                if (mod != null && !mod.IsEmpty() && Matches(mod.ItemClass, tag, key)
                    && TryGetAffixTierIndex(mod.ItemClass.Name, out int index))
                    tiers.Add(index + 1);
            }
        }
    }
}
