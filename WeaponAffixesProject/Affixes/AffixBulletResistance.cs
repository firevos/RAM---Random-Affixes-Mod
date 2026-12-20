using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes;

internal static class AffixBulletResistance
{
    private const string AffixTag = "bulletresistance";
    private static readonly float[] DamageTaken = { 0.95f, 0.90f, 0.85f, 0.80f, 0.75f, 0.70f, 0.50f };
    private static readonly FastTags<TagGroup.Global> GunTag = FastTags<TagGroup.Global>.GetTag("gun");
    private static readonly FastTags<TagGroup.Global> RangedTurretTag = FastTags<TagGroup.Global>.GetTag("turretRanged");

    private static bool IsBulletHit(EntityPlayer player, DamageSource source)
    {
        if (source == null || source.GetSource() != EnumDamageSource.External ||
            source.GetDamageType() != EnumDamageTypes.Piercing ||
            source.AttackingItem == null || source.AttackingItem.IsEmpty())
            return false;

        ItemClass item = source.AttackingItem.ItemClass;
        if (item == null)
            return false;

        // Placed gun turrets pass their ammunition as the attacking item, even when
        // their owner is a player. These are the vanilla turret ammunition definitions.
        if (item.Name == "ammo9mmBulletBall" || item.Name == "ammo762mmBulletBall" ||
            item.Name == "ammoShotgunShell")
            return true;

        Entity attacker = player.world?.GetEntity(source.getEntityId());
        if (attacker is EntityTurret && item.HasAnyTags(RangedTurretTag))
            return true;

        return attacker is EntityPlayer && attacker.entityId != player.entityId && item.HasAnyTags(GunTag);
    }

    private static void Apply(EntityAlive target, DamageSource source, ref int damage)
    {
        if (damage <= 0 || target is not EntityPlayer player || !IsBulletHit(player, source))
            return;

        ItemValue helmet = player.equipment?.GetSlotItem((int)EquipmentSlots.Head);
        float multiplier = 1f;
        foreach (int tier in AffixUtils.GetAllAffixesFromItem(helmet, AffixTag))
            multiplier *= DamageTaken[tier - 1];

        if (multiplier < 1f)
            damage = Math.Max(1, (int)Math.Round(damage * multiplier, MidpointRounding.AwayFromZero));
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.damageEntityLocal))]
    private static class AfterArmor
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var armor = AccessTools.Method(typeof(Equipment), nameof(Equipment.CalcDamage));
            var strength = AccessTools.Field(typeof(DamageResponse), nameof(DamageResponse.Strength));
            var apply = AccessTools.Method(typeof(AffixBulletResistance), nameof(Apply));
            for (int i = 1; i < code.Count; i++)
            {
                if (!code[i].Calls(armor))
                    continue;

                // Reuse the response address already supplied to vanilla's armor calculation.
                for (int j = i - 1; j > 0; j--)
                {
                    if (code[j].opcode != OpCodes.Ldflda || !Equals(code[j].operand, strength))
                        continue;
                    if (code[j - 1].opcode != OpCodes.Ldloca && code[j - 1].opcode != OpCodes.Ldloca_S)
                        break;

                    code.InsertRange(i + 1, new[]
                    {
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Ldarg_1),
                        new CodeInstruction(code[j - 1].opcode, code[j - 1].operand),
                        new CodeInstruction(OpCodes.Ldflda, strength),
                        new CodeInstruction(OpCodes.Call, apply)
                    });
                    return code;
                }
                break;
            }
            throw new InvalidOperationException("RAM could not locate the post-armor damage calculation.");
        }
    }
}


