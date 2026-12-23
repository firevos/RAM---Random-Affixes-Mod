using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class LootContainerTokenAbundance
{
    private sealed class RollState
    {
        internal bool GlobalTokenRolled;
    }

    private const int GlobalTokenDropChance = 5000;

    private static readonly FastTags<TagGroup.Global> TokenChanceTag = FastTags<TagGroup.Global>.Parse("ramTokenLootBonus");

    private const string TokenScaledMetadataKey = "ramTokenAbundanceScaled";

    // SpawnItem is static. All rolls for one container share the same result list.
    private static readonly ConditionalWeakTable<List<ItemStack>, RollState> RolledLists = new();

    private static readonly string[] WeightedGlobalTokenNames =
    {
        AffixToken.Reroll, AffixToken.Reroll, AffixToken.Reroll, AffixToken.Reroll, AffixToken.Reroll,
        AffixToken.Extraction, AffixToken.Extraction, AffixToken.Extraction,
        AffixToken.Swap, AffixToken.Swap, AffixToken.Swap,
        AffixToken.Upgrade, AffixToken.Unlock, AffixToken.Chaos
    };

    private static readonly HashSet<string> TokenNames = new(WeightedGlobalTokenNames) { "affixBlankToken" };

    internal static void ScaleTokenStacks(List<ItemStack> spawnedItems)
    {
        if (spawnedItems == null || spawnedItems.Count == 0)
        {
            return;
        }
        int abundance = Math.Max(0, RamSandboxOptions.GetTokenLootAbundanceValue());
        for (int i = spawnedItems.Count - 1; i >= 0; i--)
        {
            ItemStack stack = spawnedItems[i];
            if (IsRamToken(stack) && (!stack.itemValue.TryGetMetadata(TokenScaledMetadataKey, out float scaled) || !(scaled > 0f)))
            {
                int scaledCount = ScaleCount(stack.count, abundance);
                if (scaledCount <= 0)
                {
                    spawnedItems.RemoveAt(i);
                }
                else
                {
                    stack.count = scaledCount;
                    stack.itemValue.SetMetadata(TokenScaledMetadataKey, 1f);
                    spawnedItems[i] = stack;
                }
            }
        }
    }

    internal static void AddGlobalTokenRoll(List<ItemStack> spawnedItems, EntityPlayer player)
    {
        if (spawnedItems == null)
        {
            return;
        }
        var rollState = RolledLists.GetOrCreateValue(spawnedItems);
        if (rollState.GlobalTokenRolled)
        {
            return;
        }
        rollState.GlobalTokenRolled = true;
        if (AffixUtils.rng.NextDouble() < Math.Min(1d, GetTokenChanceMultiplier(player) / GlobalTokenDropChance))
        {
            string tokenName = WeightedGlobalTokenNames[AffixUtils.rng.Next(WeightedGlobalTokenNames.Length)];
            ItemClass tokenClass = ItemClass.GetItemClass(tokenName);
            if (tokenClass != null)
            {
                ItemValue tokenValue = new ItemValue(tokenClass.Id);
                spawnedItems.Add(new ItemStack(tokenValue, 1));
            }
        }
    }

    internal static void EnsureGuaranteedToken(GameRandom random, List<ItemStack> spawnedItems, int capacity)
    {
        if (spawnedItems == null || capacity <= 0)
            return;

        int tokenIndex = spawnedItems.FindIndex(stack => IsRamToken(stack) && stack.count > 0);
        if (tokenIndex < 0)
        {
            string tokenName = WeightedGlobalTokenNames[random.Next(WeightedGlobalTokenNames.Length)];
            var tokenClass = ItemClass.GetItemClass(tokenName);
            if (tokenClass == null)
                return;

            var value = new ItemValue(tokenClass.Id);
            value.SetMetadata(TokenScaledMetadataKey, 1f);
            tokenIndex = spawnedItems.Count;
            spawnedItems.Add(new ItemStack(value, 1));
        }

        // A prior bonus may already have put the token beyond physical capacity.
        if (tokenIndex >= capacity)
            spawnedItems[capacity - 1] = spawnedItems[tokenIndex];
        if (spawnedItems.Count > capacity)
            spawnedItems.RemoveRange(capacity, spawnedItems.Count - capacity);
    }

    private static float GetTokenChanceMultiplier(EntityPlayer player)
    {
        return player == null ? 1f : EffectManager.GetValue(PassiveEffects.LootProb, null, 1f, player,
            tags: TokenChanceTag, calcHoldingItem: false, calcProgression: false,
            calcBuffs: false, calcChallenges: false);
    }

    private static bool IsRamToken(ItemStack stack)
    {
        return stack != null && stack.itemValue != null && stack.itemValue.ItemClass != null && TokenNames.Contains(stack.itemValue.ItemClass.Name);
    }

    private static int ScaleCount(int count, int abundance)
    {
        if (count <= 0 || abundance <= 0)
        {
            return 0;
        }
        int guaranteedRolls = abundance / 100;
        int extraRollChance = abundance % 100;
        int scaledCount = count * guaranteedRolls;
        if (extraRollChance == 0)
            return scaledCount;

        for (int i = 0; i < count; i++)
        {
            if (AffixUtils.rng.Next(100) < extraRollChance)
            {
                scaledCount++;
            }
        }
        return scaledCount;
    }
}
