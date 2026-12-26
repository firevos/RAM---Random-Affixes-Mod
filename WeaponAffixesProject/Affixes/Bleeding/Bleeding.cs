using System;

namespace WeaponAffixesProject;

internal static class Bleeding
{
    internal const string BuffName = "buffInjuryBleeding";
    internal const string Timer = "$bleedDuration";
    internal const string Counter = "bleedCounter";
    private static readonly FastTags<TagGroup.Global> WeaponTags = FastTags<TagGroup.Global>.Parse("tool,melee");

    internal static void ScaleTimer(EntityBuffs buffs, float multiplier, bool netSync)
    {
        float duration = buffs.GetCustomVar(Timer);
        if (duration > 0f && multiplier != 1f)
            buffs.SetCustomVar(Timer, duration * multiplier, netSync);
    }

    internal static ItemValue GetSourceItem(EntityBuffs buffs, int instigatorId, string instigatorItemName)
    {
        if (buffs.parent == null || instigatorId == buffs.parent.entityId ||
            buffs.parent.world?.GetEntity(instigatorId) is not EntityPlayer player)
            return null;

        ItemValue item = player.inventory?.holdingItemItemValue;
        if (item == null || item.IsEmpty() || !item.ItemClass.ItemTags.Test_AnySet(WeaponTags) ||
            (!string.IsNullOrEmpty(instigatorItemName) &&
             !string.Equals(item.ItemClass.Name, instigatorItemName, StringComparison.OrdinalIgnoreCase)))
            return null;

        return item;
    }
}
