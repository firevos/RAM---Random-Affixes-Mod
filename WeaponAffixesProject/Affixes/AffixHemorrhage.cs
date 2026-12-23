using System;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixHemorrhage
{
    private const string BleedBuff = "buffInjuryBleeding";
    private const string BonusCVar = "$ramHemorrhageBonus";
    private static readonly float[] Bonuses = { 0.075f, 0.15f, 0.225f, 0.3f, 0.375f, 0.45f, 0.6f };

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class RecordBleedBonus
    {
        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId,
            string _instigatorItemName, EntityBuffs.BuffStatus __result)
        {
            if ((int)__result != 0 || !string.Equals(_name, BleedBuff, StringComparison.OrdinalIgnoreCase) ||
                AffixDebilitator.IsSpreading)
                return;

            ItemValue item = AffixUtils.GetBleedSourceItem(__instance, _instigatorId, _instigatorItemName);
            float bonus = 0f;
            if (item != null)
                foreach (int tier in AffixUtils.GetAllAffixesFromItem(item, "hemorrhage"))
                    bonus += Bonuses[tier - 1];

            // Vanilla shares one bleed stack counter and timer per enemy.
            // Keep the latest application's bonus until it is refreshed or removed.
            SetBonus(__instance, bonus);
        }
    }

    internal static void TransferBonus(EntityBuffs source, EntityBuffs target) =>
        SetBonus(target, source.GetCustomVar(BonusCVar));

    private static void SetBonus(EntityBuffs buffs, float bonus)
    {
        if (buffs.GetCustomVar(BonusCVar) != bonus)
            buffs.SetCustomVar(BonusCVar, bonus, true);
    }
}
