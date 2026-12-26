using System;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class AffixColdBlooded
{
    private static readonly float[] DamageTaken = { .95f, .90f, .85f, .80f, .75f, .70f, .55f };
    private static readonly FastTags<TagGroup.Global> Zombie = FastTags<TagGroup.Global>.GetTag("zombie");

    // FrostDamage calls this at the shared post-armor damage calculation.
    internal static void Apply(EntityPlayer player, DamageSource source, ref int damage)
    {
        if (player.world?.GetEntity(source.getEntityId()) is not EntityAlive attacker ||
            !attacker.HasAnyTags(Zombie) || !attacker.Buffs.HasBuff(FrostDamage.BuffName) ||
            attacker.Buffs.HasBuff("buffIsOnFire"))
            return;

        float multiplier = 1f;
        foreach (int tier in AffixUtils.GetAllAffixesFromArmor(player, "coldblooded"))
            multiplier *= DamageTaken[tier - 1];

        if (multiplier < 1f)
            damage = Math.Max(1, (int)Math.Round(damage * multiplier, MidpointRounding.AwayFromZero));
    }
}
