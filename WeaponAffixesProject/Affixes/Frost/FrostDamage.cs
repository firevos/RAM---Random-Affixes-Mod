using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes.Frost;

[HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.damageEntityLocal))]
internal static class FrostDamage
{
    internal const string BuffName = "buffRamFrost";
    private static readonly FastTags<TagGroup.Global> Blunt = FastTags<TagGroup.Global>.GetTag("blunt");
    private static readonly FastTags<TagGroup.Global> Zombie = FastTags<TagGroup.Global>.GetTag("zombie");

    private static void Apply(EntityAlive target, ref DamageResponse hit)
    {
        if (hit.Strength <= 0 || hit.Source?.GetSource() != EnumDamageSource.External)
            return;

        if (target is EntityPlayer player)
        {
            AffixColdBlooded.Apply(player, hit.Source, ref hit.Strength);
            return;
        }

        if (hit.Source.AttackingItem is not ItemValue item || item.IsEmpty() ||
            item.ItemClass?.HasAnyTags(Blunt) != true || !target.HasAnyTags(Zombie) ||
            !target.Buffs.HasBuff(BuffName) || target.Buffs.HasBuff("buffIsOnFire"))
            return;

        hit.Strength = (int)Math.Round(hit.Strength * 1.25, MidpointRounding.AwayFromZero);
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = new List<CodeInstruction>(instructions);
        var strength = AccessTools.Field(typeof(DamageResponse), nameof(DamageResponse.Strength));
        var fraction = AccessTools.Method(typeof(EntityAlive), nameof(EntityAlive.GetDamageFraction));

        // Both armor paths converge on the first damage fraction calculation. Leave
        // its branch target intact so fatal hits and health loss use the same result.
        for (int i = 4; i < code.Count; i++)
        {
            if (!code[i].Calls(fraction) || code[i - 1].opcode != OpCodes.Conv_R4 ||
                !code[i - 2].LoadsField(strength) || code[i - 3].opcode != OpCodes.Ldloc_0 ||
                code[i - 4].opcode != OpCodes.Ldarg_0)
                continue;

            code.InsertRange(i - 3, new[]
            {
                new CodeInstruction(OpCodes.Dup),
                new CodeInstruction(OpCodes.Ldloca_S, (byte)0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(FrostDamage), nameof(Apply)))
            });
            return code;
        }
        throw new InvalidOperationException("RAM could not locate the final hit strength for frost.");
    }
}
