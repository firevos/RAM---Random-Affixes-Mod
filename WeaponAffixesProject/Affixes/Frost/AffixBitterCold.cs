using System;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class AffixBitterCold
{
    private const string BonusKey = "$ramFrostBonusDamage";
    private const float DryDamagePerSecond = 2f;
    private static readonly float[] Bonuses = { .10f, .20f, .30f, .40f, .50f, .60f, .90f };

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class RecordFrostBonus
    {
        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId,
            string _instigatorItemName, bool _netSync, EntityBuffs.BuffStatus __result)
        {
            if ((int)__result != 0 || !_netSync ||
                !string.Equals(_name, FrostDamage.BuffName, StringComparison.OrdinalIgnoreCase) ||
                AffixDebilitator.IsSpreading)
                return;

            float bonus = __instance.parent?.world?.GetEntity(_instigatorId) is EntityPlayer player
                ? FrostAffixBonus.Get(player, _instigatorItemName, "bittercold", Bonuses) : 0f;
            // Keep the bonus with the application, even if the player changes equipment.
            SetBonus(__instance, DryDamagePerSecond * bonus);
        }
    }

    internal static void TransferBonus(EntityBuffs source, EntityBuffs target) =>
        SetBonus(target, source.GetCustomVar(BonusKey));

    private static void SetBonus(EntityBuffs buffs, float damage)
    {
        if (buffs.GetCustomVar(BonusKey) != damage)
            buffs.SetCustomVar(BonusKey, damage, true);
    }
}
