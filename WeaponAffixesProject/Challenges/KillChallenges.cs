namespace WeaponAffixesProject;

internal static class KillChallenges
{
    internal static void Record(ItemValue heldItem)
    {
        if (heldItem == null || heldItem.IsEmpty())
            return;

        int totalAffixes = 0;
        int rareAffixes = 0;
        int mythicAffixes = 0;
        CountAffixes(heldItem.cosmeticMods, ref totalAffixes, ref rareAffixes, ref mythicAffixes);
        CountAffixes(heldItem.modifications, ref totalAffixes, ref rareAffixes, ref mythicAffixes);

        if (totalAffixes > 0)
            ChallengeEvents.UsedItem("affixModEntityDamagePerc1");

        if (totalAffixes >= 3)
            ChallengeEvents.UsedItem("affixModEntityDamagePerc5");

        if (rareAffixes > 0)
            ChallengeEvents.UsedItem("affixModEntityDamagePerc4");

        if (totalAffixes >= 6)
            ChallengeEvents.UsedItem("affixModEntityDamageBase2");

        if (mythicAffixes >= 5)
            ChallengeEvents.UsedItem("affixModEntityDamageBase4");

        if (totalAffixes >= 11)
            ChallengeEvents.UsedItem("affixModEntityDamageBase5");
    }

    private static void CountAffixes(ItemValue[] mods, ref int totalAffixes, ref int rareAffixes, ref int mythicAffixes)
    {
        if (mods == null)
            return;

        foreach (var mod in mods)
        {
            var item = mod?.ItemClass;
            if (item == null || mod.IsEmpty() || !AffixUtils.IsAffixMod(item))
                continue;

            totalAffixes++;
            if (!AffixUtils.TryGetAffixTierIndex(item.Name, out int tierIndex))
                continue;

            if (tierIndex + 1 >= 3)
                rareAffixes++;

            if (tierIndex + 1 >= AffixUtils.MaxNormallyObtainableAffixTier)
                mythicAffixes++;
        }
    }
}
