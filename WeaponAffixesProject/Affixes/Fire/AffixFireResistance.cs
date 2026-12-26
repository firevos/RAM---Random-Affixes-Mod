using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes;

internal static class AffixFireResistance
{
    private const string AffixTag = "fireresistance";
    private const int WaterImmunityTier = 6;
    private static readonly float[] DamageTaken = { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f, 0.4f, 0.2f };

    private static bool IsBurn(BuffClass buff) =>
        buff != null && buff.DamageType == EnumDamageTypes.Heat;

    private static float GetMultiplier(EntityPlayer player, bool water)
    {
        float multiplier = 1f;
        foreach (int tier in AffixUtils.GetAllAffixesFromArmor(player, AffixTag))
        {
            if (water)
            {
                if (tier >= WaterImmunityTier)
                    return 0f;
            }
            else
                multiplier *= DamageTaken[tier - 1];
        }
        return multiplier;
    }

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.ModifyValue))]
    private static class BurnEffects
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var original = AccessTools.Method(typeof(BuffClass), nameof(BuffClass.ModifyValue));
            var replacement = AccessTools.Method(typeof(AffixFireResistance), nameof(ScaleBurnContribution));
            bool replaced = false;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(original))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    replaced = true;
                }
                yield return instruction;
            }
            if (!replaced)
                throw new InvalidOperationException("RAM could not locate the buff effect calculation.");
        }
    }

    private static void ScaleBurnContribution(BuffClass buff, EntityAlive self, PassiveEffects effect,
        BuffValue value, ref float baseValue, ref float percentValue, FastTags<TagGroup.Global> tags)
    {
        float previous = baseValue;
        buff.ModifyValue(self, effect, value, ref baseValue, ref percentValue, tags);
        if ((effect != PassiveEffects.HealthChangeOT && effect != PassiveEffects.WaterChangeOT) ||
            baseValue >= previous || !IsBurn(buff) || self is not EntityPlayer player)
            return;

        // Scale the individual contribution to the aggregate stat. The separate damage tick
        // uses the original buff rate so it can retain vanilla's exact rounding.
        float multiplier = GetMultiplier(player, effect == PassiveEffects.WaterChangeOT);
        if (multiplier != 1f)
            baseValue = previous + (baseValue - previous) * multiplier;
    }

    [HarmonyPatch(typeof(PlayerEntityStats), nameof(PlayerEntityStats.UpdatePlayerHealthOT))]
    private static class PlayerBurnDamage
    {
        private static void Prefix(PlayerEntityStats __instance, float __0)
        {
            AffixPyromancer.BeginHealthTick(__instance, __0);
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var damageEntity = AccessTools.Method(typeof(Entity), nameof(Entity.DamageEntity),
                new[] { typeof(DamageSource), typeof(int), typeof(bool), typeof(float) });
            for (int i = 2; i < code.Count - 6; i++)
            {
                if (!code[i - 2].IsLdloc() || !code[i - 1].IsLdloc() ||
                    code[i].opcode != OpCodes.Neg || !code[i + 1].LoadsConstant(0.5f) ||
                    code[i + 2].opcode != OpCodes.Add || code[i + 3].opcode != OpCodes.Conv_I4 ||
                    !code[i + 6].Calls(damageEntity))
                    continue;

                // The preceding two loads are the DamageSource and the negative health change.
                // Pass the source and stats into the replacement for vanilla's per-tick rounding.
                code[i + 1].opcode = OpCodes.Ldarg_0;
                code[i + 1].operand = null;
                code[i + 2].opcode = code[i - 2].opcode;
                code[i + 2].operand = code[i - 2].operand;
                code[i + 3].opcode = OpCodes.Call;
                code[i + 3].operand = AccessTools.Method(typeof(AffixFireResistance), nameof(RoundDamage));
                return code;
            }
            throw new InvalidOperationException("RAM could not locate player buff damage rounding.");
        }
    }

    private static int RoundDamage(float damage, PlayerEntityStats stats, DamageSource source)
    {
        if (!IsBurn(source.BuffClass) || stats.m_entity is not EntityPlayer player)
            return (int)(damage + 0.5f);

        float multiplier = GetMultiplier(player, false);
        if (AffixPyromancer.TryCapDamage(stats, damage, multiplier, out int cappedDamage))
            return cappedDamage;

        if (multiplier == 1f)
            return (int)(damage + 0.5f);

        // Vanilla rounds each half-second tick before dealing damage. Apply resistance to that
        // rounded damage so the total is proportional to the health a player would actually lose.
        // Carry fractions between ticks to avoid rounding small resisted burns down to immunity.
        int vanillaDamage = (int)(damage + 0.5f);
        float accumulated = vanillaDamage * multiplier + stats.buffDamageRemainder;
        int wholeDamage = (int)(accumulated + 0.00001f);
        stats.buffDamageRemainder = Math.Max(0f, accumulated - wholeDamage);
        return wholeDamage;
    }
}
