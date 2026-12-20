using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixGoldenTouch
{
    private static readonly double[] Chances = { 0, 0, 0, 0, 0, 0.003, 0.005, 0.01 };

    internal static double GetChance(ItemValue item)
    {
        if (item == null || item.IsEmpty())
            return 0;

        double chance = 0;
        foreach (int tier in AffixUtils.GetAllAffixesFromItem(item, "goldentouch"))
            chance += Chances[tier];
        return System.Math.Min(1, chance);
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.AwardKill))]
    private static class AwardGold
    {
        private static void Postfix(EntityAlive killer, EntityAlive killedEntity)
        {
            if (ConnectionManager.Instance?.IsServer != true || killer is not EntityPlayer player
                || killedEntity == null || !killedEntity.HasAnyTags(FastTags<TagGroup.Global>.GetTag("zombie")))
                return;

            // Prefer the item recorded by the damage source for delayed kills.
            ItemValue item = killedEntity.lastDamageResponse.Source?.AttackingItem;
            if (item == null || item.IsEmpty())
                item = player.inventory?.holdingItemItemValue;

            double chance = GetChance(item);
            if (chance > 0 && AffixUtils.rng.NextDouble() < chance)
                GameEventManager.Current.HandleAction("action_give_gold", player, player, false);
        }
    }
}

