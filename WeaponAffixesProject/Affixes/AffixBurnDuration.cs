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

            string timer;
            float duration;
            switch (_name)
            {
                case "buffBurningFlamingArrow":
                    timer = "$buffBurningFlamingArrowDuration";
                    duration = 14f;
                    break;
                case "buffBurningMolotov":
                    timer = "%buffBurningMolotovDuration";
                    duration = 16f;
                    break;
                case "buffBurningElement":
                    timer = "$buffBurningElementDuration";
                    duration = 10f;
                    break;
                default:
                    return;
            }

            // The game records the initiating entity for projectile, area and
            // min-event buffs. Environmental burns have no player initiator.
            if (__instance.parent.world.GetEntity(_instigatorId) is not EntityPlayer player)
                return;

            float bonus = 0f;
            foreach (int tier in AffixUtils.GetAllAffixesFromArmor(player, "burnduration"))
                bonus += Bonuses[tier - 1];

            if (bonus <= 0f)
                return;

            float current = __instance.GetCustomVar(timer);
            // Fireman's Almanac sets these timers before applying the buff.
            if (timer == "%buffBurningMolotovDuration" && current == 18f)
                duration = 18f;
            else if (timer == "$buffBurningFlamingArrowDuration" && current == 16f)
                duration = 16f;

            // Never multiply the remaining timer on refresh.
            __instance.SetCustomVar(timer, Math.Max(current, duration * (1f + bonus)), true);
        }
    }
}

