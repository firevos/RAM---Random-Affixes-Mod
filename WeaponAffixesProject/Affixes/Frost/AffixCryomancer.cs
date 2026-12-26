using System;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class AffixCryomancer
{
    private const int FreezeAfterTicks = 18 * 20;
    private const string EligibleKey = "$ramAbsoluteZeroEligible";
    private const string ExposureOffsetKey = "$ramFrostExposureOffsetTicks";
    private static readonly FastTags<TagGroup.Global> ZombieTag = FastTags<TagGroup.Global>.GetTag("zombie");

    internal static bool IsFrozen(EntityAlive target)
    {
        if (!target)
            return false;
        var buffs = target.Buffs;
        if (buffs == null || buffs.GetCustomVar(EligibleKey) <= 0f || target.IsDead() ||
            buffs.HasBuff("buffIsOnFire"))
            return false;

        BuffValue frost = GetActiveFrost(buffs);
        return frost != null && GetExposureTicks(buffs, frost) >= FreezeAfterTicks;
    }

    private static BuffValue GetActiveFrost(EntityBuffs buffs)
    {
        BuffValue frost = buffs.GetBuff(FrostDamage.BuffName);
        return frost != null && !frost.Remove && !frost.Finished && !frost.Invalid && !frost.Paused ? frost : null;
    }

    private static float GetExposureTicks(EntityBuffs buffs, BuffValue frost) =>
        Math.Max(0f, buffs.GetCustomVar(ExposureOffsetKey) + frost.DurationInTicks);

    private static void SetState(EntityBuffs buffs, float elapsedTicks, bool eligible, BuffValue frost, bool netSync)
    {
        // The game resets elapsed duration on replacement. The offset retains
        // the continuous exposure (including save/load) separately from expiry.
        SetValue(buffs, ExposureOffsetKey, elapsedTicks - frost.DurationInTicks, netSync);
        SetValue(buffs, EligibleKey, eligible ? 1f : 0f, netSync);
    }

    private static void SetValue(EntityBuffs buffs, string key, float value, bool netSync)
    {
        if (buffs.GetCustomVar(key) != value)
            buffs.SetCustomVar(key, value, netSync, _forceSendToClients: netSync);
    }

    internal static void Refresh(EntityBuffs buffs, BuffValue frost)
    {
        float exposure = GetExposureTicks(buffs, frost);
        frost.DurationInTicks = 0;
        SetValue(buffs, ExposureOffsetKey, exposure, true);
    }

    // Debilitator copies remaining duration, but the new target has only just
    // become frosted. In particular it must never inherit an already frozen pose.
    internal static void StartTransferredFrost(EntityBuffs buffs, BuffValue frost, EntityPlayer player) =>
        SetState(buffs, 0f, AffixSets.IsActive(player, AffixSets.Cryomancer), frost, true);

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class TrackExposure
    {
        private struct Exposure
        {
            internal float Ticks;
            internal bool Eligible;
        }

        private static void Prefix(EntityBuffs __instance, string _name, out Exposure __state)
        {
            __state = default;
            if (!string.Equals(_name, FrostDamage.BuffName, StringComparison.OrdinalIgnoreCase))
                return;

            BuffValue frost = GetActiveFrost(__instance);
            if (frost == null)
                return;

            __state.Ticks = GetExposureTicks(__instance, frost);
            __state.Eligible = __instance.GetCustomVar(EligibleKey) > 0f;
        }

        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId, bool _netSync,
            EntityBuffs.BuffStatus __result, Exposure __state)
        {
            if ((int)__result != 0 || !string.Equals(_name, FrostDamage.BuffName, StringComparison.OrdinalIgnoreCase) ||
                AffixDebilitator.IsSpreading || __instance.parent?.HasAnyTags(ZombieTag) != true)
                return;

            BuffValue frost = GetActiveFrost(__instance);
            if (frost == null)
                return;

            bool eligible = __state.Eligible ||
                (__instance.parent.world?.GetEntity(_instigatorId) is EntityPlayer player &&
                 AffixSets.IsActive(player, AffixSets.Cryomancer));
            SetState(__instance, __state.Ticks, eligible, frost, _netSync);
        }
    }
}
