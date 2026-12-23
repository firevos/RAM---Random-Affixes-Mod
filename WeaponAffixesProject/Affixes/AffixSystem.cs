using System;
using System.Collections.Generic;
using System.Linq;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class AffixSystem
{
    private const string AffixesRolledMetadataKey = "ramAffixesRolled";

    public static void ApplyAffixToLootCheck(List<ItemStack> spawnedItems, EntityPlayer player)
    {
        if (spawnedItems == null) return;

        foreach (var stack in spawnedItems)
        {
            try
            {
                var item = stack?.itemValue;
                if (!CanRollLootAffixes(item))
                    continue;

                if (item.TryGetMetadata(AffixesRolledMetadataKey, out float rolled) && rolled > 0)
                    continue;
                ApplyAffixMods(item, player);
            }
            catch (Exception e)
            {
                if (RamDebug.Enabled)
                    Log.Out($"Failed to roll loot affixes: '{e}'");
            }
        }
    }

    private static bool CanRollLootAffixes(ItemValue item) =>
        item?.ItemClass != null && item.ModificationCount > 0 && item.Quality > 0 &&
        !item.ItemClass.HasAnyTags(FastTags<TagGroup.Global>.GetTag("noMods")) && AffixUtils.IsEquipment(item.ItemClass);

    internal static bool CanChaosReroll(ItemValue item) =>
        CanRollLootAffixes(item) && !item.IsEmpty() && !item.ItemClass.HasAnyTags(AffixUtils.UniqueAffixTag);

    internal static bool TryCreateChaosReroll(ItemValue original, EntityPlayer player, out ItemValue result)
    {
        result = null;
        if (!CanChaosReroll(original))
            return false;

        // Stage the roll on a copy so a failed roll leaves the original item untouched.
        ItemValue candidate = original.Clone();
        // Match the cosmetic-slot initialization of a freshly created ItemValue.
        candidate.ResizeCosmeticMods(0);
        if (candidate.ItemClass.HasAnyTags(ItemClassModifier.CosmeticItemTags))
            candidate.ResizeCosmeticMods(1);

        if (!RollLootAffixes(candidate, player))
            return false;

        WeaponUpgrades.ResetProgressForChaos(candidate, player);
        result = candidate;
        return true;
    }

    internal static void ApplyUniqueAffixes(ItemValue itemValue)
    {
        var mods = itemValue.ItemClass.ItemTags.GetTagNames()
            .Where(tag => tag.Contains("affixMod") || tag.Contains("uniqueAffix"))
            .Select(tag => ItemClassModifier.GetItem(tag))
            .ToArray();
        itemValue.SetCosmeticMods(mods);
    }

    internal static void ApplyAffixMods(ItemValue itemValue, EntityPlayer player)
    {
        if (itemValue == null)
        {
            if (RamDebug.Enabled)
                Log.Out("ItemValue is null");
            return;
        }

        if (itemValue.ItemClass.HasAnyTags(AffixUtils.UniqueAffixTag))
        {
            if (itemValue.ItemClass.Name != "meleeWpnBladeT1HuntingKnifeUnique")
                itemValue.Quality = 7;
            ApplyUniqueAffixes(itemValue);
            return;
        }

        RollLootAffixes(itemValue, player);
    }

    private static bool RollLootAffixes(ItemValue itemValue, EntityPlayer player)
    {
        var pool = new AffixPool(itemValue);
        if (pool.IsEmpty)
            return false;

        int remaining = CountModsToApply(itemValue, player);
        itemValue.SetMetadata(AffixesRolledMetadataKey, 1f);
        for (int slot = 0; remaining > 0 && slot < itemValue.cosmeticMods.Length; slot++)
        {
            var installed = itemValue.cosmeticMods[slot];
            if (installed != null && !installed.IsEmpty())
                continue;

            int tier = AffixRarity.RollTierIndex(itemValue, player);
            if (!pool.TrySelect(tier, out var selected))
                break;

            itemValue.SetCosmeticMod(slot, new ItemValue(selected.Id));
            remaining--;
            if (remaining == 0)
                break;
            pool.ExcludeFamily(selected);
            if (pool.IsEmpty)
                break;
        }
        // A roll can legitimately produce zero affixes under low abundance settings.
        return true;
    }

    internal static int CountModsToApply(ItemValue itemValue, EntityPlayer player)
    {
        if (itemValue == null || itemValue.IsEmpty())
        {
            if (RamDebug.Enabled)
                Log.Out("ItemValue is null in countmodstoapply");
            return 0;
        }

        int affixSlots = Math.Max(1, itemValue.ModificationCount);
        int maxAffixes = AffixUtils.GetEffectiveMaxAffixes(player);

        int magicFindLvl = AffixUtils.GetProgressionLevel(player, "perkMagicFind");
        if (AffixUtils.ChallengeGroupIsCompleted(player, "ram advanced"))
            affixSlots++;
        if (magicFindLvl > 3 && itemValue.Quality == 6) affixSlots++;
        affixSlots = Math.Min(affixSlots, maxAffixes);

        // Count existing affixes
        int currentAffixes = 0;
        if (itemValue.cosmeticMods != null)
        {
            foreach (var mod in itemValue.cosmeticMods)
                if (mod?.ItemClass != null && AffixUtils.IsAffixMod(mod.ItemClass)) currentAffixes++;
        }

        int missingAffixes = Math.Max(0, affixSlots - currentAffixes);
        int abundanceLimitedAffixes = RollAffixAbundance(missingAffixes, maxAffixes - currentAffixes);
        int targetSlots = currentAffixes + abundanceLimitedAffixes;

        if (targetSlots > (itemValue.cosmeticMods?.Length ?? 0))
            itemValue.ResizeCosmeticMods(targetSlots);

        return abundanceLimitedAffixes;
    }

    private static int RollAffixAbundance(int intendedAffixes, int availableSlots)
    {
        if (intendedAffixes <= 0 || availableSlots <= 0)
            return 0;

        int abundance = Math.Max(0, Math.Min(200, RamSandboxOptions.GetAffixAbundanceValue()));
        int affixesToAdd = 0;

        for (int i = 0; i < intendedAffixes && affixesToAdd < availableSlots; i++)
        {
            if (abundance < 100)
            {
                if (AffixUtils.rng.Next(0, 100) < abundance)
                    affixesToAdd++;
                continue;
            }

            affixesToAdd++;

            int bonusChance = abundance - 100;
            if (affixesToAdd < availableSlots && bonusChance > 0 && AffixUtils.rng.Next(0, 100) < bonusChance)
                affixesToAdd++;
        }

        return affixesToAdd;
    }

    internal static bool UpgradeAffix(ItemValue itemValue, IReadOnlyList<int> candidates, ref string affixName)
    {
        if (candidates.Count == 0)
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

        if (!(ItemClass.GetItemClass(newName) is ItemClassModifier newAffix)) return false;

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
        if (itemValue == null || itemValue.IsEmpty())
            return false;

        int slots = itemValue.cosmeticMods?.Length ?? 0;
        if (slots >= AffixUtils.GetEffectiveMaxAffixes(player))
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
        var mods = item.cosmeticMods;
        if (mods == null || mods.Length == 0)
            return totalAffixes > 0 && AddNewAffix(item, ref affixName, false, player);

        bool hasRoom = mods.Length < totalAffixes;
        if (hasRoom && (mods[0] == null || mods[0].IsEmpty() || !AffixUtils.IsAffixMod(mods[0].ItemClass)
            || AffixUtils.rng.Next(100) > AffixUtils.UnlockRollThreshold))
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
