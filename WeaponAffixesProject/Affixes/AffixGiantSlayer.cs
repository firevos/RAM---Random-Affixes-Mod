using System;
using HarmonyLib;

namespace WeaponAffixesProject;

public static class AffixGiantSlayer
{
    [HarmonyPatch]
    public static class EntityAliveBaseDamageCaller
    {
        [HarmonyReversePatch]
        [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.DamageEntity))]
        public static int CallBase(EntityAlive __instance, DamageSource ds, int strength, bool critical, float impulseScale = 1f)
        {
            throw new NotImplementedException();
        }
    }

    public static void GiantSlayerCheck(EntityEnemy __instance, DamageSource _damageSource)
    {
        if (_damageSource.AttackingItem == null || __instance.Health <= 0)
            return;

        var giantslayers = AffixUtils.GetAllAffixesFromItem(_damageSource.AttackingItem, "giantslayer");

        int successCount = 0;
        for (int i = 0; i < giantslayers.Count; i++)
        {
            int value = giantslayers[i];
            int chance = value switch { 6 => 25, 7 => 40, _ => value * 4 };
            if (AffixUtils.rng.Next(0, 100) < chance)
                successCount++;
        }

        if (successCount == 0)
            return;

        float damage = (float)__instance.GetMaxHealth() / 100 * 5;
        if (__instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("boss")))
            damage /= 2;

        for (int i = 0; i < successCount; i++)
            EntityAliveBaseDamageCaller.CallBase(__instance, _damageSource, (int)damage, false);
    }
}
