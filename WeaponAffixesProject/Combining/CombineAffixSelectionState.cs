using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace WeaponAffixesProject;

internal static class CombineAffixSelectionState
{
    private enum Choice { Default, ItemA, ItemB }

    private static readonly ConditionalWeakTable<XUiC_CombineWindowGroup, Choice[]> Selections = new();

    internal static bool IsSelected(XUiC_CombineWindowGroup group, int slot, bool itemB) =>
        group != null && slot >= 0 && slot < AffixUtils.MaxSlots &&
        Selections.TryGetValue(group, out var choices) &&
        choices[slot] == (itemB ? Choice.ItemB : Choice.ItemA);

    internal static void Toggle(XUiC_CombineWindowGroup group, int slot, bool itemB)
    {
        if (group == null || slot < 0 || slot >= AffixUtils.MaxSlots)
            return;

        var choices = Selections.GetValue(group, _ => new Choice[AffixUtils.MaxSlots]);
        var choice = itemB ? Choice.ItemB : Choice.ItemA;
        choices[slot] = choices[slot] == choice ? Choice.Default : choice;
    }

    internal static void ClearIfSelected(XUiC_CombineWindowGroup group, int slot, bool itemB)
    {
        if (IsSelected(group, slot, itemB))
            Toggle(group, slot, itemB);
    }

    internal static void Clear(XUiC_CombineWindowGroup group)
    {
        if (group != null)
            Selections.Remove(group);
    }

    internal static ItemValue[] BuildResultAffixes(XUiC_CombineWindowGroup group, ItemValue itemA, ItemValue itemB)
    {
        if (AffixUtils.HasFixedAffixes(itemA))
            return ItemValueExtensions.CloneItemValueArray(itemA.cosmeticMods);

        int limit = AffixProgression.GetConfiguredMaxAffixes();
        var result = new List<ItemValue>(limit);
        for (int i = 0; i < limit; i++)
        {
            var fromB = GetSlot(itemB, i);
            var affix = IsSelected(group, i, true) && !IsGodlikeAffix(fromB) ? fromB : GetSlot(itemA, i);
            if (affix != null && !affix.IsEmpty())
                result.Add(affix.Clone());
        }
        return result.ToArray();
    }

    internal static int CountImports(XUiC_CombineWindowGroup group, ItemValue itemB, out int mythics)
    {
        mythics = 0;
        if (AffixUtils.HasFixedAffixes(itemB))
            return 0;

        int count = 0;
        int limit = AffixProgression.GetConfiguredMaxAffixes();
        for (int i = 0; i < limit; i++)
        {
            var affix = GetSlot(itemB, i);
            if (!IsSelected(group, i, true) || affix == null || affix.IsEmpty() || IsGodlikeAffix(affix))
                continue;

            count++;
            if (AffixUtils.TryGetAffixTierIndex(affix.ItemClass?.Name, out int index) && index + 1 == AffixUtils.MaxNormallyObtainableAffixTier)
                mythics++;
        }
        return count;
    }

    internal static ItemValue GetSlot(ItemValue item, int slot) =>
        item?.cosmeticMods is { } mods && slot >= 0 && slot < mods.Length ? mods[slot] : null;

    internal static bool IsGodlikeAffix(ItemValue affix) =>
        affix != null && !affix.IsEmpty() && AffixUtils.TryGetAffixTierIndex(affix.ItemClass?.Name, out int index)
        && index + 1 == AffixUtils.MaxRecognizedAffixTier;
}
