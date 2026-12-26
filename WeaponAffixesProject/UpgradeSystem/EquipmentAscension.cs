using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

internal static class EquipmentAscension
{
    internal const int KillsPerAscension = 5_000;
    internal const int BaseMaxAscensions = 3;
    internal const int LegendaryMaxAscensions = 4;

    internal static List<int> GetMythicAffixSlots(ItemValue item)
    {
        var slots = new List<int>();
        if (item.cosmeticMods == null)
            return slots;

        for (int i = 0; i < item.cosmeticMods.Length; i++)
        {
            ItemValue affix = item.cosmeticMods[i];
            if (affix?.ItemClass == null || !AffixUtils.IsAffixMod(affix.ItemClass))
                continue;
            if (AffixUtils.TryGetAffixTierIndex(affix.ItemClass.Name, out int tierIndex) &&
                tierIndex + 1 == AffixUtils.MaxNormallyObtainableAffixTier)
                slots.Add(i);
        }

        return slots;
    }

    internal static int AscendMythicAffixes(ItemValue item, List<int> mythicSlots, float ascensions)
    {
        bool isFourthAscension = ascensions >= BaseMaxAscensions;
        int requestedUpgrades = isFourthAscension
            ? mythicSlots.Count
            : AffixProgression.GetConfiguredMaxAffixes() <= 6 ? 1 : 2;
        int upgradeCount = Math.Min(requestedUpgrades, mythicSlots.Count);
        int ascended = 0;

        for (int i = 0; i < upgradeCount; i++)
        {
            int selectedListIndex = AffixUtils.rng.Next(mythicSlots.Count);
            int affixSlot = mythicSlots[selectedListIndex];
            mythicSlots.RemoveAt(selectedListIndex);

            ItemClassModifier oldAffix = item.cosmeticMods[affixSlot].ItemClass as ItemClassModifier;
            if (oldAffix == null)
                continue;

            string godlikeName = AffixUtils.GetAffixBaseName(oldAffix.Name) + AffixUtils.MaxRecognizedAffixTier;
            if (ItemClass.GetItemClass(godlikeName, false) is not ItemClassModifier godlikeAffix)
            {
                if (RamDebug.Enabled)
                    Log.Out($"[Affix] Godlike affix '{godlikeName}' was not found.");
                continue;
            }

            AffixSystem.ReplaceAffix(item, affixSlot, godlikeAffix);
            ascended++;
        }

        return ascended;
    }
}
