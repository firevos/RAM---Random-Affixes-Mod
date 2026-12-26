using System;
using System.Collections.Generic;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class LootAffixBonuses
{
    private static readonly FastTags<TagGroup.Global> Ammo = FastTags<TagGroup.Global>.Parse("ammo");
    private static readonly FastTags<TagGroup.Global> Food = FastTags<TagGroup.Global>.Parse("food");
    private static readonly FastTags<TagGroup.Global> Medical = FastTags<TagGroup.Global>.Parse("medical");
    private static readonly FastTags<TagGroup.Global> QuantityTags = Ammo | Food | Medical;

    internal static float GetArmorMultiplier(PassiveEffects effect, EntityPlayer player, FastTags<TagGroup.Global> tags)
    {
        return player == null ? 1f : EffectManager.GetValue(effect, null, 1f, player, tags: tags,
            calcHoldingItem: false, calcProgression: false, calcBuffs: false, calcChallenges: false);
    }

    [HarmonyPatch(typeof(LootContainer), "SpawnItem")]
    private static class Quantity
    {
        // Use a RAM-only context tag to keep vanilla from applying the same
        // modifier again. Apply the bonus after vanilla's quantity calculation
        // so its per-roll stack cap cannot discard the bonus.
        private static readonly FastTags<TagGroup.Global> AmmoBonus = FastTags<TagGroup.Global>.Parse("ramAmmoLootBonus");
        private static readonly FastTags<TagGroup.Global> FoodBonus = FastTags<TagGroup.Global>.Parse("ramFoodLootBonus");
        private static readonly FastTags<TagGroup.Global> MedicalBonus = FastTags<TagGroup.Global>.Parse("ramMedicalLootBonus");

        private struct RollState
        {
            internal float Multiplier;
            internal long PreviousCount;
        }

        private static void Prefix(ItemValue lootItemValue, int countToSpawn, EntityPlayer player,
            List<ItemStack> spawnedItems, out RollState __state)
        {
            __state = default;
            ItemClass item = lootItemValue?.ItemClass;
            if (player == null || item == null || countToSpawn < 1 || !item.HasAnyTags(QuantityTags))
                return;

            var tags = FastTags<TagGroup.Global>.Parse(string.Empty);
            if (item.HasAnyTags(Ammo))
                tags |= AmmoBonus;
            if (item.HasAnyTags(Food))
                tags |= FoodBonus;
            if (item.HasAnyTags(Medical))
                tags |= MedicalBonus;

            float multiplier = GetArmorMultiplier(PassiveEffects.LootQuantity, player, tags);
            if (multiplier <= 1f)
                return;

            __state.Multiplier = multiplier;
            foreach (ItemStack stack in spawnedItems)
                if (stack.itemValue.type == lootItemValue.type)
                    __state.PreviousCount += stack.count;
        }

        private static void Postfix(GameRandom random, ItemValue lootItemValue,
            List<ItemStack> spawnedItems, ref int slotsLeft, bool __result, RollState __state)
        {
            if (__result && __state.Multiplier > 1f)
                AddBonusStacks(random, spawnedItems, lootItemValue.type,
                    __state.PreviousCount, __state.Multiplier, ref slotsLeft);
        }
    }

    internal static void AddBonusStacks(GameRandom random, List<ItemStack> spawnedItems,
        int itemType, long previousCount, float multiplier, ref int slotsLeft)
    {
        long currentCount = 0;
        ItemStack template = null;
        foreach (ItemStack stack in spawnedItems)
        {
            if (stack.itemValue.type != itemType)
                continue;
            currentCount += stack.count;
            template = stack;
        }

        // Only scale the items produced by this roll, including any that vanilla
        // merged into earlier stacks. Earlier rolls have already had their bonus.
        long addedCount = currentCount - previousCount;
        if (template == null || addedCount <= 0)
            return;

        double bonus = Math.Min(addedCount * (double)(multiplier - 1f), int.MaxValue);
        int remaining = (int)bonus;
        double fraction = bonus - remaining;
        if (fraction > 0 && remaining < int.MaxValue && random.NextDouble() < fraction)
            remaining++;

        int maxCount = template.itemValue.ItemClass.MaxCount;
        if (maxCount < 1)
            return;

        foreach (ItemStack stack in spawnedItems)
        {
            if (stack.itemValue.type != itemType)
                continue;
            int amount = Math.Min(remaining, Math.Max(0, maxCount - stack.count));
            stack.count += amount;
            remaining -= amount;
            if (remaining == 0)
                return;
        }

        while (remaining > 0 && slotsLeft > 0)
        {
            int amount = Math.Min(remaining, maxCount);
            spawnedItems.Add(new ItemStack(template.itemValue.Clone(), amount));
            remaining -= amount;
            slotsLeft--;
        }
    }
}
