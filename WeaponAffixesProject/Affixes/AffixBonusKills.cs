namespace WeaponAffixesProject;

public static class AffixBonusKills
{
    public static int CheckBonusKills(EntityAlive __instance, EntityPlayerLocal player, ItemValue item)
    {
        var instances = AffixUtils.GetAllAffixesFromItem(item, "bonuskill");
        if (instances.Count == 0)
            return 1;

        int total = 0;
        bool hasGodlike = false;
        for (int i = 0; i < instances.Count; i++)
        {
            int tier = instances[i];
            total += tier;
            hasGodlike |= tier == AffixUtils.MaxRecognizedAffixTier;
        }

        int chance;
        if (__instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("charged")) ||
            __instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("infernal")))
            chance = total * 15;
        else if (__instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("radiated")))
            chance = hasGodlike && total < 10 ? 110 : total * 10;
        else if (__instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("feral")))
            chance = hasGodlike && total < 10 ? 50 : total * 5;
        else
            return 1;

        // Even a guaranteed bonus consumes a roll, preserving later seeded outcomes.
        return AffixUtils.rng.Next(100) < chance ? 2 : 1;
    }
}
