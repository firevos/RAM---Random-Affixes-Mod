using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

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

	private static readonly ConditionalWeakTable<LootContainer, RollState> RolledContainers = new ConditionalWeakTable<LootContainer, RollState>();

	private static readonly ConditionalWeakTable<List<ItemStack>, RollState> RolledLists = new ConditionalWeakTable<List<ItemStack>, RollState>();

	private static readonly string[] WeightedGlobalTokenNames = new string[13]
	{
		"affixRerollToken", "affixRerollToken", "affixRerollToken", "affixRerollToken", "affixRerollToken", "affixExtractionToken", "affixExtractionToken", "affixExtractionToken", "affixSwapToken", "affixSwapToken",
		"affixSwapToken", "affixUpgradeToken", "affixUnlockToken"
	};

	private static readonly HashSet<string> TokenNames = new HashSet<string> { "affixBlankToken", "affixRerollToken", "affixExtractionToken", "affixSwapToken", "affixUpgradeToken", "affixUnlockToken" };

	internal static void ScaleTokenStacks(List<ItemStack> spawnedItems)
	{
		if (spawnedItems == null || spawnedItems.Count == 0)
		{
			return;
		}
		int abundance = Math.Max(0, CustomSandboxSettings.GetInt("TokenLootAbundance", 100));
		for (int i = spawnedItems.Count - 1; i >= 0; i--)
		{
			ItemStack stack = spawnedItems[i];
			if (IsRamToken(stack) && (!stack.itemValue.TryGetMetadata("ramTokenAbundanceScaled", out float scaled) || !(scaled > 0f)))
			{
				int scaledCount = ScaleCount(stack.count, abundance);
				if (scaledCount <= 0)
				{
					spawnedItems.RemoveAt(i);
				}
				else
				{
					stack.count = scaledCount;
					stack.itemValue.SetMetadata("ramTokenAbundanceScaled", 1f);
					spawnedItems[i] = stack;
				}
			}
		}
	}

	internal static void AddGlobalTokenRoll(LootContainer container, List<ItemStack> spawnedItems, EntityPlayer player)
	{
		if (spawnedItems == null)
		{
			return;
		}
		RollState rollState = ((container != null) ? RolledContainers.GetOrCreateValue(container) : RolledLists.GetOrCreateValue(spawnedItems));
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
		if (tokenIndex >= 0)
		{
			// An existing token satisfies the guarantee, including when a prior
			// loot bonus appended it beyond the physical container capacity.
			if (tokenIndex >= capacity)
			{
				spawnedItems[capacity - 1] = spawnedItems[tokenIndex];
			}
			if (spawnedItems.Count > capacity)
				spawnedItems.RemoveRange(capacity, spawnedItems.Count - capacity);
			return;
		}

		string tokenName = WeightedGlobalTokenNames[random.Next(WeightedGlobalTokenNames.Length)];
		ItemClass tokenClass = ItemClass.GetItemClass(tokenName);
		if (tokenClass == null)
			return;

		var value = new ItemValue(tokenClass.Id);
		value.SetMetadata(TokenScaledMetadataKey, 1f);
		var token = new ItemStack(value, 1);
		if (spawnedItems.Count < capacity)
			spawnedItems.Add(token);
		else
		{
			spawnedItems[capacity - 1] = token;
			if (spawnedItems.Count > capacity)
				spawnedItems.RemoveRange(capacity, spawnedItems.Count - capacity);
		}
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
		for (int i = 0; i < count; i++)
		{
			if (extraRollChance > 0 && AffixUtils.rng.Next(100) < extraRollChance)
			{
				scaledCount++;
			}
		}
		return scaledCount;
	}
}
