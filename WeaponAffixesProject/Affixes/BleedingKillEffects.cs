using System;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.ClientKill))]
internal static class BleedingKillEffects
{
    private const string BleedBuff = "buffInjuryBleeding";
    private const string BleedCounter = "bleedCounter";

    private static void Prefix(EntityAlive __instance, DamageResponse _dmResponse)
    {
        // ClientKill checks the base death flag. IsDead also includes a pending fatal damage response.
        if (__instance.bDead || __instance.Buffs == null)
            return;

        BuffValue bleed = __instance.Buffs.GetBuff(BleedBuff);
        if (bleed == null || bleed.Remove || bleed.Invalid || bleed.Paused)
            return;

        float stacks = __instance.Buffs.GetCustomVar(BleedCounter);
        if (stacks <= 0f)
            return;

        EntityPlayer player = ResolveKiller(__instance, _dmResponse.Source, bleed);
        // Apply the effects only on the owning peer.
        if (player == null || player == __instance || player.isEntityRemote || player.IsDead())
            return;

        AffixBloodHarvest.Heal(player, stacks);
        AffixBloodFrenzy.Refresh(player);
    }

    private static EntityPlayer ResolveKiller(EntityAlive victim, DamageSource source, BuffValue bleed)
    {
        if (victim.entityThatKilledMe != null)
            return victim.entityThatKilledMe as EntityPlayer;

        if (source == null || victim.world == null)
            return null;

        int instigatorId = source.getEntityId();
        if (instigatorId >= 0)
            return victim.world.GetEntity(instigatorId) as EntityPlayer;

        if (source.BuffClass == null)
            return null;

        // Vanilla damage-over-time uses a DamageSource with no entity ID.
        // BloodLoss damage packets may omit the buff name, but retain the type.
        string buffName = source.BuffClass.Name;
        if (string.IsNullOrEmpty(buffName) && source.GetDamageType() == EnumDamageTypes.BloodLoss)
            buffName = BleedBuff;

        if (string.IsNullOrEmpty(buffName))
            return null;

        BuffValue fatalBuff = string.Equals(buffName, BleedBuff, StringComparison.OrdinalIgnoreCase)
            ? bleed
            : victim.Buffs.GetBuff(buffName);

        return fatalBuff != null && !fatalBuff.Remove && !fatalBuff.Invalid && fatalBuff.InstigatorId >= 0
            ? victim.world.GetEntity(fatalBuff.InstigatorId) as EntityPlayer
            : null;
    }
}


