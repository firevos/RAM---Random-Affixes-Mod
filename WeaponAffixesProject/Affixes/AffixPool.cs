using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

// A roll owns its candidate lists. Removing a family never affects another item.
internal sealed class AffixPool
{
    private readonly List<ItemClassModifier>[] tiers = new List<ItemClassModifier>[AffixUtils.MaxNormallyObtainableAffixTier];

    internal bool IsEmpty { get; private set; } = true;

    internal AffixPool(ItemValue item)
    {
        if (ItemClass.list == null)
            return;

        var tags = item.ItemClass.ItemTags;
        foreach (var entry in ItemClass.list)
        {
            if (entry is not ItemClassModifier mod || !mod.Name.StartsWith("affixMod", StringComparison.Ordinal)
                || !AffixUtils.TryGetAffixTierIndex(mod.Name, out int index) || index >= tiers.Length
                || !mod.InstallableTags.Test_AnySet(tags) || mod.DisallowedTags.Test_AnySet(tags))
                continue;

            tiers[index] ??= new List<ItemClassModifier>();
            tiers[index].Add(mod);
            IsEmpty = false;
        }
    }

    internal void ExcludeFamily(ItemClassModifier mod)
    {
        if (string.IsNullOrEmpty(mod?.Name))
            return;

        string prefix = AffixUtils.GetAffixBaseName(mod.Name);
        IsEmpty = true;
        foreach (var tier in tiers)
        {
            if (tier == null)
                continue;
            tier.RemoveAll(candidate => candidate.Name.StartsWith(prefix, StringComparison.Ordinal));
            if (tier.Count > 0)
                IsEmpty = false;
        }
    }

    internal bool TrySelect(int preferredTier, out ItemClassModifier selected)
    {
        selected = null;
        if (IsEmpty)
            return false;

        // Prefer the lower tier when two available tiers are equally close.
        preferredTier = Math.Max(0, Math.Min(tiers.Length - 1, preferredTier));
        for (int distance = 0; distance < tiers.Length; distance++)
        {
            if (TryPick(preferredTier - distance, out selected) ||
                (distance > 0 && TryPick(preferredTier + distance, out selected)))
                return true;
        }
        return false;
    }

    private bool TryPick(int index, out ItemClassModifier selected)
    {
        var tier = index >= 0 && index < tiers.Length ? tiers[index] : null;
        selected = tier?.Count > 0 ? tier[AffixUtils.rng.Next(tier.Count)] : null;
        return selected != null;
    }
}
