using System;
using System.Collections.Generic;
using System.Linq;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class AffixLootRolls
{
    private const string AffixesRolledMetadataKey = "ramAffixesRolled";
    private const string ToiletKnifeName = "meleeWpnBladeT1HuntingKnifeUnique";
    private const int UniqueQuality = 7;

    internal static void ApplyToLoot(List<ItemStack> spawnedItems, EntityPlayer player)
    {
        if (spawnedItems == null)
            return;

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
        !item.ItemClass.HasAnyTags(AffixUtils.NoModsTag) && AffixUtils.IsEquipment(item.ItemClass);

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

    private static void ApplyAffixMods(ItemValue itemValue, EntityPlayer player)
    {
        if (itemValue.ItemClass.HasAnyTags(AffixUtils.UniqueAffixTag))
        {
            ApplyUniqueAffixes(itemValue);
            return;
        }

        RollLootAffixes(itemValue, player);
    }

    internal static ItemValue CreateUniqueLootItem(ItemClass itemClass, int lootStage)
    {
        // Toilets use the vanilla qualQ1Template. All other RAM uniques finish at quality 7.
        int quality = itemClass.Name == ToiletKnifeName ? 1 : UniqueQuality;
        var item = new ItemValue(itemClass.Id, quality, quality, true);

        if (itemClass.Stats != null)
        {
            var random = GameRandomManager.Instance.CreateGameRandom(item.Seed);
            try
            {
                itemClass.AddGSStats(item, lootStage, random);
            }
            finally
            {
                GameRandomManager.Instance.FreeGameRandom(random);
            }
        }

        ApplyUniqueAffixes(item);
        return item;
    }

    private static void ApplyUniqueAffixes(ItemValue itemValue)
    {
        if (itemValue.ItemClass.Name != ToiletKnifeName)
            itemValue.Quality = UniqueQuality;

        var mods = itemValue.ItemClass.ItemTags.GetTagNames()
            .Where(tag => tag.Contains("affixMod") || tag.Contains("uniqueAffix"))
            .Select(tag => ItemClassModifier.GetItem(tag))
            .ToArray();
        itemValue.SetCosmeticMods(mods);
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
                Log.Out("Cannot roll affixes on an empty item.");
            return 0;
        }

        int affixSlots = Math.Max(1, itemValue.ModificationCount);
        int maxAffixes = AffixProgression.GetEffectiveMaxAffixes(player, out bool advancedCompleted);

        int magicFindLevel = AffixProgression.GetProgressionLevel(player, AffixProgression.MagicFind);
        if (advancedCompleted)
            affixSlots++;
        if (magicFindLevel > 3 && itemValue.Quality == 6)
            affixSlots++;
        affixSlots = Math.Min(affixSlots, maxAffixes);

        int currentAffixes = 0;
        if (itemValue.cosmeticMods != null)
        {
            foreach (var mod in itemValue.cosmeticMods)
                if (AffixUtils.IsAffixMod(mod?.ItemClass))
                    currentAffixes++;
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
}
