using System;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class AffixDeepFreeze
{
    private const string DurationKey = "$ramFrostDurationMax";
    private const string AffixTag = "deepfreeze";
    private static readonly float[] Bonuses = { .05f, .10f, .15f, .20f, .25f, .30f, .50f };
    private static readonly Func<object, object> Copy = AccessTools.MethodDelegate<Func<object, object>>(
        AccessTools.Method(typeof(object), "MemberwiseClone"));

    private static bool IsFrost(string name) =>
        string.Equals(name, FrostDamage.BuffName, StringComparison.OrdinalIgnoreCase);

    private static void IsolateDefinition(BuffValue buff)
    {
        if (buff != null && ReferenceEquals(buff.BuffClass, BuffManager.GetBuff(FrostDamage.BuffName)))
            buff.cachedBuff = (BuffClass)Copy(buff.BuffClass);
    }

    [HarmonyPatch(typeof(BuffValue), MethodType.Constructor,
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(BuffClass) })]
    private static class IsolateNewFrost
    {
        private static void Postfix(BuffValue __instance, string _buffEffectGroupId)
        {
            if (IsFrost(_buffEffectGroupId))
                IsolateDefinition(__instance);
        }
    }

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class ExtendFrost
    {
        private static void Prefix(EntityBuffs __instance, string _name, int _instigatorId,
            bool _netSync, ref float _buffDuration, string _instigatorItemName)
        {
            if (!IsFrost(_name))
                return;

            // AddBuff's replace path mutates the cached definition as well.
            IsolateDefinition(__instance.GetBuff(FrostDamage.BuffName));
            float duration = _buffDuration < 0f
                ? BuffManager.GetBuff(FrostDamage.BuffName).InitialDurationMax : _buffDuration;

            // Replicated applications and Debilitator transfers already carry a duration.
            if (_netSync && !AffixDebilitator.IsSpreading &&
                __instance.parent?.world?.GetEntity(_instigatorId) is EntityPlayer player)
            {
                duration *= 1f + FrostAffixBonus.Get(player, _instigatorItemName, AffixTag, Bonuses);
            }

            // Always pass an explicit duration so a weaker reapplication returns
            // to its own maximum, and network replicas receive the same duration.
            _buffDuration = duration;
        }

        private static void Postfix(EntityBuffs __instance, string _name, EntityBuffs.BuffStatus __result)
        {
            if (!IsFrost(_name) || (int)__result != 0)
                return;
            BuffValue buff = __instance.GetBuff(FrostDamage.BuffName);
            if (buff != null)
                __instance.SetCustomVar(DurationKey, buff.BuffClass.DurationMax, false);
        }
    }

    // BuffValue serialization saves elapsed ticks only. Persist the maximum in
    // the owning entity's CVars to restore the same expiry after loading.
    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.Read))]
    private static class RestoreDuration
    {
        private static void Postfix(EntityBuffs __instance)
        {
            BuffValue buff = __instance.GetBuff(FrostDamage.BuffName);
            if (buff == null)
                return;

            IsolateDefinition(buff);
            float duration = __instance.GetCustomVar(DurationKey);
            if (duration > 0f)
                buff.BuffClass.DurationMax = duration;
        }
    }
}
