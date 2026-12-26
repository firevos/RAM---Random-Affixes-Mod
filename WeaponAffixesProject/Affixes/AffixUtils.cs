using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

internal static class AffixUtils
{
    internal static readonly Random rng = new();

    internal static readonly FastTags<TagGroup.Global> AffixTag = FastTags<TagGroup.Global>.GetTag("affix_mod");

    internal static readonly FastTags<TagGroup.Global> UniqueAffixTag = FastTags<TagGroup.Global>.GetTag("unique_affix_mod");

    internal static readonly FastTags<TagGroup.Global> WeaponTag = FastTags<TagGroup.Global>.GetTag("weapon");

    internal static readonly FastTags<TagGroup.Global> ArmorTag = FastTags<TagGroup.Global>.GetTag("armor");

    internal static readonly FastTags<TagGroup.Global> ToolTag = FastTags<TagGroup.Global>.GetTag("tool");

    internal static readonly FastTags<TagGroup.Global> NoModsTag = FastTags<TagGroup.Global>.GetTag("noMods");

    internal const int MaxNormallyObtainableAffixTier = 6;

    internal const int MaxRecognizedAffixTier = 7;

    internal const int UnlockRollThreshold = 67;
    internal const int MaxSlots = 10;

    internal static bool IsEquipment(ItemClass item) =>
        item != null && item.HasAnyTags(WeaponTag | ArmorTag | ToolTag);

    internal static bool HasFixedAffixes(ItemValue item) =>
        item?.ItemClass?.HasAnyTags(UniqueAffixTag) == true;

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
            return false;

        int tier = affixName[affixName.Length - 1] - '0';
        if (tier < 1 || tier > MaxRecognizedAffixTier)
            return false;

        tierIndex = tier - 1;
        return true;
    }

    internal static string GetAffixBaseName(string affixName)
    {
        return TryGetAffixTierIndex(affixName, out _) ? affixName.Substring(0, affixName.Length - 1) : affixName;
    }

    internal static int CountAffixesAtTier(ItemValue[] mods, int tier, bool includeHigher = false)
    {
        if (mods == null)
            return 0;

        int count = 0;
        foreach (var mod in mods)
        {
            var item = mod?.ItemClass;
            if (item == null || mod.IsEmpty() || !IsAffixMod(item) || !TryGetAffixTierIndex(item.Name, out int index))
                continue;

            if (index + 1 == tier || includeHigher && index + 1 > tier)
                count++;
        }
        return count;
    }

    internal static IReadOnlyList<int> GetAllAffixesFromItem(ItemValue item, string tagName)
    {
        List<int> tiers = null;
        AddTiers(item, FastTags<TagGroup.Global>.GetTag(tagName), NormalizeAffixLookupText(tagName), ref tiers);
        return tiers is null ? Array.Empty<int>() : tiers;
    }

    internal static IReadOnlyList<int> GetAllAffixesFromArmor(EntityPlayer player, string tagName)
    {
        var equipment = player?.equipment;
        if (equipment == null)
            return Array.Empty<int>();

        List<int> tiers = null;
        var tag = FastTags<TagGroup.Global>.GetTag(tagName);
        string key = NormalizeAffixLookupText(tagName);
        int slots = equipment.GetSlotCount();
        for (int i = 0; i < slots; i++)
            AddTiers(equipment.GetSlotItem(i), tag, key, ref tiers);
        return tiers is null ? Array.Empty<int>() : tiers;
    }

    // Most hits have no matching affix. Only allocate a result list on the first match.
    private static void AddTiers(ItemValue item, FastTags<TagGroup.Global> tag, string key, ref List<int> tiers)
    {
        if (item == null)
            return;
        AddTiers(item.cosmeticMods, tag, key, ref tiers);
        AddTiers(item.modifications, tag, key, ref tiers);
    }

    private static void AddTiers(ItemValue[] mods, FastTags<TagGroup.Global> tag, string key, ref List<int> tiers)
    {
        if (mods == null)
            return;

        foreach (var mod in mods)
        {
            if (mod == null || mod.IsEmpty())
                continue;
            var item = mod.ItemClass;
            if (Matches(item, tag, key) && TryGetAffixTierIndex(item.Name, out int index))
                (tiers ??= new List<int>()).Add(index + 1);
        }
    }

    internal static float GetArmorBonus(EntityPlayer player, string tagName, float[] bonuses) =>
        SumBonuses(GetAllAffixesFromArmor(player, tagName), bonuses, 0f);

    internal static float GetItemBonus(ItemValue item, string tagName, float[] bonuses, float total = 0f) =>
        SumBonuses(GetAllAffixesFromItem(item, tagName), bonuses, total);

    private static float SumBonuses(IReadOnlyList<int> tiers, float[] bonuses, float total)
    {
        for (int i = 0; i < tiers.Count; i++)
            total += bonuses[tiers[i] - 1];
        return total;
    }
}
