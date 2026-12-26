using System;
using WeaponBuffMod.HarmonyPatches;

namespace WeaponAffixesProject;

internal static class AffixRarity
{
    private static readonly int[][] baseWeightsByQuality =
    {
        null,
        new[] { 100 },
        new[] { 67, 33 },
        new[] { 50, 30, 20 },
        new[] { 33, 28, 22, 17 },
        new[] { 30, 25, 20, 15, 10 },
        new[] { 25, 23, 19, 15, 11, 7 }
    };

    private static readonly int[][] veryLowWeightsByQuality =
    {
        null,
        new[] { 100 },
        new[] { 85, 15 },
        new[] { 75, 20, 5 },
        new[] { 65, 23, 9, 3 },
        new[] { 58, 24, 12, 5, 1 },
        new[] { 52, 25, 14, 6, 2, 1 }
    };

    private static readonly int[][] lowWeightsByQuality =
    {
        null,
        new[] { 100 },
        new[] { 75, 25 },
        new[] { 60, 28, 12 },
        new[] { 45, 30, 17, 8 },
        new[] { 40, 28, 18, 10, 4 },
        new[] { 36, 28, 18, 11, 5, 2 }
    };

    private static readonly int[][] highWeightsByQuality =
    {
        null,
        new[] { 100 },
        new[] { 55, 45 },
        new[] { 38, 32, 30 },
        new[] { 24, 26, 25, 25 },
        new[] { 20, 22, 23, 20, 15 },
        new[] { 17, 18, 20, 20, 15, 10 }
    };

    private static readonly int[][] veryHighWeightsByQuality =
    {
        null,
        new[] { 100 },
        new[] { 42, 58 },
        new[] { 26, 31, 43 },
        new[] { 15, 20, 28, 37 },
        new[] { 12, 16, 22, 25, 25 },
        new[] { 10, 12, 16, 20, 22, 20 }
    };

    // Qualities start at one. Tier indices start at zero.
    internal static int RollTierIndex(ItemValue item, EntityPlayer player)
    {
        int quality = Math.Max(1, Math.Min((int)item.Quality, AffixUtils.MaxNormallyObtainableAffixTier));
        int tier = RollAffixTier(quality);
        int magicFind = AffixProgression.GetProgressionLevel(player, AffixProgression.MagicFind);
        int limit = magicFind < 3 ? quality : AffixUtils.MaxNormallyObtainableAffixTier;
        while (tier + 1 < limit && AffixUtils.rng.Next(100) < magicFind * 5)
            tier++;
        return tier;
    }

    private static int RollAffixTier(int itemQuality)
    {
        int[] weights = GetRarityWeightsByQuality()[itemQuality];
        int totalWeight = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            totalWeight += weights[i];
        }
        int roll = AffixUtils.rng.Next(0, totalWeight);
        int cumulative = 0;
        for (int j = 0; j < weights.Length; j++)
        {
            cumulative += weights[j];
            if (roll < cumulative)
            {
                return j;
            }
        }
        return weights.Length - 1;
    }

    private static int[][] GetRarityWeightsByQuality()
    {
        return RamSandboxOptions.GetAffixRarityValue() switch
        {
            25 => veryLowWeightsByQuality,
            50 => lowWeightsByQuality,
            150 => highWeightsByQuality,
            200 => veryHighWeightsByQuality,
            _ => baseWeightsByQuality,
        };
    }
}
