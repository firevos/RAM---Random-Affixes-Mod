using System.Collections.Generic;

namespace WeaponAffixesProject;

internal static class LegendaryLootChallengeTracking
{
    private const string NaturalMythicChallengeEvent = "affixModLevelDamage7";

    internal static void CheckNaturalMythicItems(List<ItemStack> spawnedItems)
    {
        if (spawnedItems == null)
        {
            return;
        }
        int requiredMythics = AffixProgression.GetNaturalMythicChallengeRequirement();
        foreach (ItemStack spawnedItem in spawnedItems)
        {
            ItemValue item = spawnedItem?.itemValue;
            if (AffixUtils.IsEquipment(item?.ItemClass) && !item.IsEmpty())
            {
                int mythicAffixes = AffixUtils.CountAffixesAtTier(item.cosmeticMods, AffixUtils.MaxNormallyObtainableAffixTier);
                if (mythicAffixes >= requiredMythics)
                {
                    ChallengeEvents.UsedItem(NaturalMythicChallengeEvent);
                    break;
                }
            }
        }
    }
}
