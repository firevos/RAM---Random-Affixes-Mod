using HarmonyLib;
using UnityEngine;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.ProcessDamageResponseLocal))]
internal static class AffixStaticShield
{
    private const float ShockSeconds = 5f;
    private static readonly int[] Ranges = { 2, 3, 4, 5, 6, 7, 10 };
    private static readonly int[] Chances = { 3, 6, 9, 12, 15, 18, 25 };
    private static readonly FastTags<TagGroup.Global> Zombie = FastTags<TagGroup.Global>.GetTag("zombie");

    private static void Postfix(EntityAlive __instance, DamageResponse _dmResponse)
    {
        if (__instance is not EntityPlayer player || player.isEntityRemote || _dmResponse.Strength <= 0 ||
            _dmResponse.Source == null || player.world?.GetEntity(_dmResponse.Source.getEntityId()) is not EntityAlive attacker ||
            !attacker.HasAnyTags(Zombie))
            return;

        var tiers = AffixUtils.GetAllAffixesFromArmor(player, "staticshield");
        if (tiers.Count == 0)
            return;

        int radius = 0;
        for (int i = 0; i < tiers.Count; i++)
            radius = Mathf.Max(radius, Ranges[tiers[i] - 1]);

        Vector3 center = player.GetPosition();
        var nearby = player.world.GetLivingEntitiesInBounds(null, new Bounds(center, Vector3.one * (2 * radius)));
        foreach (EntityAlive target in nearby)
        {
            if (target.IsDead() || !target.HasAnyTags(Zombie))
                continue;

            float distanceSquared = target.GetDistanceSq(center);
            for (int i = 0; i < tiers.Count; i++)
            {
                int tier = tiers[i];
                int range = Ranges[tier - 1];
                if (distanceSquared > range * range || AffixUtils.rng.Next(100) >= Chances[tier - 1])
                    continue;

                target.Buffs.AddBuff(AffixConductivity.Shock, player.entityId, _buffDuration: ShockSeconds);
                break;
            }
        }
    }
}
