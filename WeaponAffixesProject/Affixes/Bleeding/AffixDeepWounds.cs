using System;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixDeepWounds
{
    private static readonly float[] Bonuses = { 0.075f, 0.15f, 0.225f, 0.3f, 0.375f, 0.45f, 0.6f };

    private sealed class PendingDuration
    {
        internal float Multiplier;
        internal bool NetSync;
    }

    private static readonly ConditionalWeakTable<BuffValue, PendingDuration> PendingDurations = new();

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class ExtendBleed
    {
        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId,
            bool _netSync, string _instigatorItemName, EntityBuffs.BuffStatus __result)
        {
            if ((int)__result != 0 || !string.Equals(_name, Bleeding.BuffName, StringComparison.OrdinalIgnoreCase) ||
                AffixDebilitator.IsSpreading)
                return;

            BuffValue buff = __instance.GetBuff(Bleeding.BuffName);
            if (buff == null)
                return;

            // A reapplication before the first tick supersedes the pending duration.
            PendingDurations.Remove(buff);
            AffixBloodreaper.RecordApplication(__instance, buff, _instigatorId, _netSync);
            ItemValue item = Bleeding.GetSourceItem(__instance, _instigatorId, _instigatorItemName);
            float durationMultiplier = item == null ? 1f : 1f + AffixUtils.GetItemBonus(item, "deepwounds", Bonuses);

            // The replace/stack event resets the timer synchronously, but a new
            // buff initializes it later on its first tick. Capture the weapon now.
            if (buff.Started)
                ApplyDuration(__instance, durationMultiplier, _netSync);
            else
                PendingDurations.Add(buff, new PendingDuration { Multiplier = durationMultiplier, NetSync = _netSync });
        }
    }

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.FireEvent),
        new[] { typeof(MinEventTypes), typeof(BuffClass), typeof(MinEventParams) })]
    private static class ExtendNewBleed
    {
        private static void Postfix(EntityBuffs __instance, MinEventTypes _eventType, BuffClass _buffClass)
        {
            if (_eventType != MinEventTypes.onSelfBuffStart ||
                !string.Equals(_buffClass?.Name, Bleeding.BuffName, StringComparison.OrdinalIgnoreCase))
                return;

            BuffValue buff = __instance.GetBuff(Bleeding.BuffName);
            if (buff == null || !PendingDurations.TryGetValue(buff, out PendingDuration pending))
                return;

            PendingDurations.Remove(buff);
            ApplyDuration(__instance, pending.Multiplier, pending.NetSync);
        }
    }

    private static void ApplyDuration(EntityBuffs buffs, float multiplier, bool netSync) =>
        Bleeding.ScaleTimer(buffs, multiplier * AffixBloodreaper.DurationMultiplier(buffs), netSync);
}
