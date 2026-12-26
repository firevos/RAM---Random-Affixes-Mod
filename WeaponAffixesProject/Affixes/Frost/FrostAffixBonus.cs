using System;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class FrostAffixBonus
{
    internal static float Get(EntityPlayer player, string instigatorItemName, string affixTag, float[] bonuses)
    {
        float total = AffixUtils.GetArmorBonus(player, affixTag, bonuses);

        ItemValue held = player.inventory?.holdingItemItemValue;
        if (held?.ItemClass != null && held.ItemClass.ItemTags.Test_AnySet(AffixUtils.WeaponTag | AffixUtils.ToolTag) &&
            (string.IsNullOrEmpty(instigatorItemName) ||
             string.Equals(held.ItemClass.Name, instigatorItemName, StringComparison.OrdinalIgnoreCase)))
        {
            total = AffixUtils.GetItemBonus(held, affixTag, bonuses, total);
        }

        return total;
    }
}
