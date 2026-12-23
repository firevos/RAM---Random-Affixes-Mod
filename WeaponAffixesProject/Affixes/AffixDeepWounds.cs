using System;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixDeepWounds
{
    private const string BleedBuff = "buffInjuryBleeding";
    private const string BleedTimer = "$bleedDuration";
    private static readonly float[] Bonuses = { 0.075f, 0.15f, 0.225f, 0.3f, 0.375f, 0.45f, 0.6f };

    private sealed class PendingBonus
    {
        internal float Value;
    }

    private static readonly ConditionalWeakTable<BuffValue, PendingBonus> PendingBonuses = new();

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class ExtendBleed
    {
        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId,
            string _instigatorItemName, EntityBuffs.BuffStatus __result)
        {
            if ((int)__result != 0 || !string.Equals(_name, BleedBuff, StringComparison.OrdinalIgnoreCase) ||
                AffixDebilitator.IsSpreading)
                return;

            BuffValue buff = __instance.GetBuff(BleedBuff);
            if (buff == null)
                return;

            // A reapplication before the first tick supersedes the pending duration.
            PendingBonuses.Remove(buff);
            ItemValue item = AffixUtils.GetBleedSourceItem(__instance, _instigatorId, _instigatorItemName);
            if (item == null)
                return;

            float bonus = 0f;
            foreach (int tier in AffixUtils.GetAllAffixesFromItem(item, "deepwounds"))
                bonus += Bonuses[tier - 1];

            if (bonus <= 0f)
                return;

            // The replace/stack event resets the timer synchronously, but a new
            // buff initializes it later on its first tick. Capture the weapon now.
            if (buff.Started)
                ExtendTimer(__instance, bonus);
            else
                PendingBonuses.Add(buff, new PendingBonus { Value = bonus });
        }
    }

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.FireEvent),
        new[] { typeof(MinEventTypes), typeof(BuffClass), typeof(MinEventParams) })]
    private static class ExtendNewBleed
    {
        private static void Postfix(EntityBuffs __instance, MinEventTypes _eventType, BuffClass _buffClass)
        {
            if (_eventType != MinEventTypes.onSelfBuffStart ||
                !string.Equals(_buffClass?.Name, BleedBuff, StringComparison.OrdinalIgnoreCase))
                return;

            BuffValue buff = __instance.GetBuff(BleedBuff);
            if (buff == null || !PendingBonuses.TryGetValue(buff, out PendingBonus pending))
                return;

            PendingBonuses.Remove(buff);
            ExtendTimer(__instance, pending.Value);
        }
    }

    private static void ExtendTimer(EntityBuffs buffs, float bonus)
    {
        float duration = buffs.GetCustomVar(BleedTimer);
        if (duration > 0f)
            buffs.SetCustomVar(BleedTimer, duration * (1f + bonus), true);
    }
}
