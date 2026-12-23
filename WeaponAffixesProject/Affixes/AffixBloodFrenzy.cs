using System.Linq;

namespace WeaponAffixesProject;

internal static class AffixBloodFrenzy
{
    private const string AffixTag = "bloodfrenzy";
    private const string BuffPrefix = "buffaffixModBloodFrenzy";

    internal static void Refresh(EntityPlayer player)
    {
        // One timer per equipped tier; the armor's XML applies each copy's
        // movement bonus while its timer is active.
        foreach (int tier in AffixUtils.GetAllAffixesFromArmor(player, AffixTag).Distinct())
            player.Buffs.AddBuff(BuffPrefix + tier, player.entityId);
    }
}
