using System;

namespace WeaponAffixesProject;

public sealed class RamAffixSource
{
    internal ItemStack ParentStack;
    internal ItemStackGrid StorageItems;
    internal int ParentSlot;
    internal bool IsCosmetic;
    internal int Slot;
    internal ItemValue Affix;

    internal string Name => Affix.ItemClass.Name;
    internal int TierIndex => AffixUtils.TryGetAffixTierIndex(Name, out int index) ? index : -1;

    internal bool SameSlotAs(RamAffixSource other) =>
        ReferenceEquals(ParentStack, other.ParentStack) && IsCosmetic == other.IsCosmetic && Slot == other.Slot;

    // Storage can change during the five seconds between scans.
    internal bool IsCurrent
    {
        get
        {
            if (StorageItems == null || ParentSlot < 0 || ParentSlot >= StorageItems.Length ||
                !ReferenceEquals(StorageItems[ParentSlot], ParentStack))
                return false;

            var item = ParentStack?.itemValue;
            var mods = IsCosmetic ? item?.cosmeticMods : item?.modifications;
            return mods != null && Slot >= 0 && Slot < mods.Length && ReferenceEquals(mods[Slot], Affix);
        }
    }

    internal bool Matches(string query)
    {
        var item = Affix.ItemClass;
        if (Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
            item.GetLocalizedItemName()?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        string key = item.DescriptionKey;
        return !string.IsNullOrEmpty(key) && Localization.Exists(key) &&
            Localization.Get(key).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
