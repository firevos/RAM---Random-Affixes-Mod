using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(EntityEnemy), nameof(EntityEnemy.DamageEntity))]
public static class EntityEnemyDamageEntity
{
    public static void Prefix(EntityEnemy __instance, DamageSource _damageSource, ref int _strength)
    {
        float bonus = 1f + AffixBringItDown.BringItDownCheck(__instance, _damageSource);
        _strength = (int)(_strength * bonus);
    }

    public static void Postfix(EntityEnemy __instance, DamageSource _damageSource)
    {
        AffixGiantSlayer.GiantSlayerCheck(__instance, _damageSource);
    }
}
