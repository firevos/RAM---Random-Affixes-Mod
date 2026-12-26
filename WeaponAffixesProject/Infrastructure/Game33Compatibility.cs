namespace WeaponAffixesProject;

internal static class Game33Compatibility
{
    internal static void SetCosmeticMods(this ItemValue item, ItemValue[] mods)
    {
        item.cosmeticMods = mods;
        item.NotifyChanged();
    }
}
