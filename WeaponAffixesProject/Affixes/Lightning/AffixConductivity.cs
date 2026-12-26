using System;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixConductivity
{
    internal const string Shock = "buffShocked";
    private static readonly float[] Bonuses = { .05f, .10f, .15f, .20f, .25f, .30f, .50f };

    // AddBuff writes DurationMax through the cached BuffClass, which otherwise
    // points at the global definition. Keep each target's shock timer independent.
    [HarmonyPatch(typeof(BuffValue), MethodType.Constructor,
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(BuffClass) })]
    private static class IsolateShockTimer
    {
        private static readonly Func<object, object> Copy = AccessTools.MethodDelegate<Func<object, object>>(
            AccessTools.Method(typeof(object), "MemberwiseClone"));

        private static void Prefix(ref BuffClass _buffClass)
        {
            if (_buffClass?.Name == Shock)
                _buffClass = (BuffClass)Copy(_buffClass);
        }
    }

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class ExtendShock
    {
        private static void Prefix(EntityBuffs __instance, string _name, int _instigatorId,
            bool _netSync, bool _fromElectrical, ref float _buffDuration)
        {
            // Network replicas already receive the adjusted duration.
            if (!_netSync || _fromElectrical || !string.Equals(_name, Shock, StringComparison.OrdinalIgnoreCase) ||
                __instance.parent?.world?.GetEntity(_instigatorId) is not EntityPlayer player)
                return;

            float bonus = AffixUtils.GetArmorBonus(player, "conductivity", Bonuses);

            if (bonus > 0f)
            {
                float duration = _buffDuration < 0f ? BuffManager.GetBuff(Shock).InitialDurationMax : _buffDuration;
                _buffDuration = duration * (1f + bonus);
            }
        }
    }
}
