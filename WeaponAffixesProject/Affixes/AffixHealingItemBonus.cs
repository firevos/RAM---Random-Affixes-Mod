using System;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes;

internal static class AffixHealingItemBonus
{
    private const string AffixTag = "healingitembonus";
    private const string MedicalHealingBuff = "buffHealHealth";
    private const string MedicalHealingRate = "medRegHealthIncSpeed";
    private const string PainkillersBuff = "buffDrugPainkillers";
    private static readonly float[] Bonuses = { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f, 0.30f, 0.50f };

    private static float GetBonus(EntityPlayer player)
    {
        float bonus = 0f;
        foreach (int tier in AffixUtils.GetAllAffixesFromArmor(player, AffixTag))
            bonus += Bonuses[tier - 1];
        return bonus;
    }

    private static bool IsMedicalHealing(MinEventActionModifyStats action, MinEventParams context)
    {
        string buffName = context.Buff?.BuffName;
        // buffHealHealth also heals from food. Only the medical rate uses Physician's CVar.
        return (action.cvarRef && string.Equals(action.refCvarName, MedicalHealingRate, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(buffName, MedicalHealingBuff, StringComparison.OrdinalIgnoreCase)) ||
            string.Equals(buffName, PainkillersBuff, StringComparison.OrdinalIgnoreCase);
    }

    [HarmonyPatch(typeof(MinEventActionModifyStats), nameof(MinEventActionModifyStats.execute))]
    private static class MedicalRecovery
    {
        private readonly struct Healing
        {
            internal readonly Stat Health;
            internal readonly float HealthBefore;
            internal readonly float Bonus;

            internal Healing(EntityPlayer player, float bonus)
            {
                Health = player.Stats.Health;
                HealthBefore = Health.Value;
                Bonus = bonus;
            }
        }

        private static void Prefix(MinEventActionModifyStats __instance, MinEventParams _params,
            out Healing __state)
        {
            __state = default;
            if (__instance.statName != "health" || __instance.operation != MinEventActionModifyStats.OperationTypes.add ||
                __instance.EventType != MinEventTypes.onSelfBuffUpdate ||
                __instance.valueType == "max" || __instance.valueType == "modifiedmax" ||
                !IsMedicalHealing(__instance, _params) ||
                _params.Self is not EntityPlayer player ||
                __instance.targets.Count != 1 || __instance.targets[0] != player)
                return;

            float bonus = GetBonus(player);
            if (bonus > 0f)
                __state = new Healing(player, bonus);
        }

        private static void Postfix(Healing __state)
        {
            if (__state.Health == null)
                return;

            // Increase the actual medical heal, preserving Physician's rate and the native timer.
            float gained = __state.Health.Value - __state.HealthBefore;
            if (gained > 0f)
                __state.Health.Value += gained * __state.Bonus;
        }
    }
    [HarmonyPatch(typeof(MinEventActionModifyCVar), nameof(MinEventActionModifyCVar.Execute))]
    private static class MedicalHud
    {
        private const string Display = ".healHealthAmountDisplay";

        private static void Postfix(MinEventActionModifyCVar __instance, MinEventParams _params)
        {
            // The final display operation adds the food portion to the medical total.
            // Only augment the medical portion, preserving mixed food healing.
            if (_params.Self is not EntityPlayer player ||
                !string.Equals(_params.Buff?.BuffName, MedicalHealingBuff, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(__instance.cvarName, Display, StringComparison.OrdinalIgnoreCase) ||
                !__instance.cvarRef ||
                !string.Equals(__instance.refCvarName, "foodHealthAmount", StringComparison.OrdinalIgnoreCase))
                return;

            float bonus = GetBonus(player);
            if (bonus <= 0f)
                return;

            var buffs = player.Buffs;
            float medical = buffs.GetCustomVar("medicalRegHealthAmount");
            float rate = buffs.GetCustomVar(MedicalHealingRate);
            buffs.SetCustomVar(Display, buffs.GetCustomVar(Display) + medical * rate / 2f * bonus, false);
        }
    }
}
