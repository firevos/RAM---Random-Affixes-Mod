using System;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixBurnDuration
{
    private static readonly float[] Bonuses = { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.9f };

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class ExtendPlayerBurn
    {
        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId, EntityBuffs.BuffStatus __result)
        {
            if ((int)__result != 0 || __instance.parent?.world == null)
                return;

            // AddBuff receives the original XML name. Preserve the exact-case trigger.
            if (_name is not (BurnTimers.FlamingArrow or BurnTimers.Molotov or BurnTimers.Element) ||
                !BurnTimers.TryGet(_name, out var burn))
                return;

            // The game records the initiating entity for projectile, area and
            // min-event buffs. Environmental burns have no player initiator.
            if (__instance.parent.world.GetEntity(_instigatorId) is not EntityPlayer player)
                return;

            float bonus = AffixUtils.GetArmorBonus(player, "burnduration", Bonuses);

            if (bonus <= 0f)
                return;

            float current = __instance.GetCustomVar(burn.CVar);
            float duration = burn.Seconds;
            // Fireman's Almanac sets these timers before applying the buff.
            if (_name == BurnTimers.Molotov && current == 18f)
                duration = 18f;
            else if (_name == BurnTimers.FlamingArrow && current == 16f)
                duration = 16f;

            // Never multiply the remaining timer on refresh.
            __instance.SetCustomVar(burn.CVar, Math.Max(current, duration * (1f + bonus)), true);
        }
    }
}
