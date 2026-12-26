using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

internal static class AffixSystem
{
    internal static bool UpgradeAffix(ItemValue itemValue, IReadOnlyList<int> candidates, ref string affixName)
    {
        if (candidates.Count == 0 || AffixUtils.HasFixedAffixes(itemValue))
            return false;

        // A token offers a single candidate. Keep the draw so later rolls stay reproducible.
        int slot = candidates[AffixUtils.rng.Next(candidates.Count)];
        var mods = itemValue?.cosmeticMods;
        if (mods == null || slot < 0 || slot >= mods.Length ||
            mods[slot]?.ItemClass is not ItemClassModifier oldAffix ||
            !AffixUtils.TryGetAffixTierIndex(oldAffix.Name, out int oldTierIndex))
            return false;

        int oldTier = oldTierIndex + 1;
        if (oldTier >= AffixUtils.MaxNormallyObtainableAffixTier)
            return false;

        string newName = AffixUtils.GetAffixBaseName(oldAffix.Name) + (oldTier + 1);

        if (ItemClass.GetItemClass(newName) is not ItemClassModifier newAffix)
            return false;

        affixName = newAffix.localizedName;
        ReplaceAffix(itemValue, slot, newAffix);

        // Upgrade an affix
        ChallengeEvents.UsedItem("affixModEntityDamagePerc2");

        if (oldTier >= 3)
            ChallengeEvents.UsedItem("affixModEntityDamagePerc6");

        if (oldTier == 5)
            ChallengeEvents.UsedItem("affixModEntityDamageBase1");

        return true;
    }

    internal static bool AddNewAffix(ItemValue itemValue, ref string affixName, bool fromToken, EntityPlayer player = null)
    {
        if (itemValue == null || itemValue.IsEmpty() || AffixUtils.HasFixedAffixes(itemValue))
            return false;

        int slots = itemValue.cosmeticMods?.Length ?? 0;
        if (slots >= AffixProgression.GetEffectiveMaxAffixes(player))
            return false;

        var pool = new AffixPool(itemValue);
        if (pool.IsEmpty)
            return false;

        // The game can provide an initial empty cosmetic slot.
        bool append = slots > 0 && itemValue.cosmeticMods[0] != null && !itemValue.cosmeticMods[0].IsEmpty();
        if (append)
        {
            foreach (var mod in itemValue.cosmeticMods)
                if (mod != null && !mod.IsEmpty())
                    pool.ExcludeFamily(mod.ItemClass as ItemClassModifier);
        }

        int tier = fromToken && AffixUtils.rng.Next(100) < 2 ? AffixUtils.MaxNormallyObtainableAffixTier - 1 : 0;
        if (!pool.TrySelect(tier, out var selected))
            return false;

        // Do not grow the item when there are no eligible modifiers left.
        if (slots == 0 || append)
            itemValue.ResizeCosmeticMods(slots + 1);

        int slot = Array.FindIndex(itemValue.cosmeticMods, mod => mod == null || mod.IsEmpty()
            || mod.ItemClass.HasAnyTags(FastTags<TagGroup.Global>.GetTag("dye")));
        if (slot < 0)
            return false;

        itemValue.SetCosmeticMod(slot, new ItemValue(selected.Id));
        affixName = selected.localizedName;
        if (!fromToken)
            ChallengeEvents.UsedItem("affixModEntityDamagePerc3");
        return true;
    }

    internal static void RemoveSlot(ItemValue item, int slot)
    {
        var mods = item.cosmeticMods;
        var remaining = new ItemValue[mods.Length - 1];
        Array.Copy(mods, remaining, slot);
        Array.Copy(mods, slot + 1, remaining, slot, remaining.Length - slot);
        item.SetCosmeticMods(remaining);
    }

    internal static void ReplaceAffix(ItemValue item, int slot, ItemClassModifier replacement)
    {
        string oldName = item.cosmeticMods[slot].ItemClass.Name;
        if (oldName.Contains("KillStreak"))
            GameManager.Instance?.myEntityPlayerLocal?.Buffs?.RemoveBuff("buff" + oldName);
        item.SetCosmeticMod(slot, new ItemValue(replacement.Id));
    }

    internal static bool CheckUpgradeUnlockAffix(ItemValue item, ref string affixName, int totalAffixes, int maxUpgrade, EntityPlayer player)
    {
        if (AffixUtils.HasFixedAffixes(item))
            return false;

        var mods = item.cosmeticMods;
        if (mods == null || mods.Length == 0)
            return totalAffixes > 0 && AddNewAffix(item, ref affixName, false, player);

        bool hasRoom = mods.Length < totalAffixes;
        if (hasRoom && (mods[0] == null || mods[0].IsEmpty() || !AffixUtils.IsAffixMod(mods[0].ItemClass)
            || AffixUtils.rng.Next(100) >= AffixUtils.UnlockRollThreshold))
        {
            if (AddNewAffix(item, ref affixName, false, player))
                return true;
        }

        int limit = Math.Min(maxUpgrade, AffixUtils.MaxNormallyObtainableAffixTier);
        var candidates = new List<int>();
        for (int i = 0; i < mods.Length; i++)
        {
            var mod = mods[i]?.ItemClass;
            if (AffixUtils.IsAffixMod(mod) && AffixUtils.TryGetAffixTierIndex(mod.Name, out int tier) && tier + 1 < limit)
                candidates.Add(i);
        }

        if (candidates.Count == 0)
            return item.cosmeticMods.Length < totalAffixes && AddNewAffix(item, ref affixName, false, player);

        return UpgradeAffix(item, candidates, ref affixName);
    }
}
