using System.Collections.Generic;

namespace WeaponAffixesProject;

public static class AffixBringItDown
{
    public static float BringItDownCheck(EntityEnemy __instance, DamageSource _damageSource)
    {
        if (_damageSource.AttackingItem == null || __instance.Health <= 1500)
            return 0f;

        EntityPlayer player = __instance.world.GetEntity(_damageSource.getEntityId()) as EntityPlayer;

        if (player == null)
            return 0f;

        int total = DamageTiers(AffixUtils.GetAllAffixesFromItem(_damageSource.AttackingItem, "bringdown"))
            + DamageTiers(AffixUtils.GetAllAffixesFromArmor(player, "bringdown"));
        return total * 0.03f;
    }

    private static int DamageTiers(IReadOnlyList<int> tiers)
    {
        int total = 0;
        for (int i = 0; i < tiers.Count; i++)
            total += tiers[i] == 7 ? 8 : tiers[i];
        return total;
    }
}
