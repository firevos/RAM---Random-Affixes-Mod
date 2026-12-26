namespace WeaponAffixesProject;

internal static class ArmorUpgrades
{
    internal static bool IsEligibleArmor(ItemValue item) =>
        item?.ItemClass != null && !item.IsEmpty() && item.ItemClass.HasAnyTags(AffixUtils.ArmorTag) &&
        !item.ItemClass.HasAnyTags(AffixUtils.NoModsTag);

    internal static ItemValue GetEquippedArmor(EntityPlayer player, EquipmentSlots slot)
    {
        var item = player?.equipment?.GetSlotItem((int)slot);
        return IsEligibleArmor(item) ? item : null;
    }

    // Older armor may already be worn before its equip effects run, or upgraded using a token.
    internal static void InitializeProgress(ItemValue item)
    {
        InitializeMetadata(item, WeaponUpgrades.KillsMetadataKey);
        InitializeMetadata(item, WeaponUpgrades.UpgradesMetadataKey);
        InitializeMetadata(item, WeaponUpgrades.NextUpgradeMetadataKey);
        InitializeMetadata(item, WeaponUpgrades.LastUpgradeMetadataKey);
    }

    private static void InitializeMetadata(ItemValue item, string key)
    {
        if (!item.TryGetMetadata(key, out float _))
            item.SetMetadata(key, 0f);
    }

    internal static void OnZombieKilled(EntityPlayerLocal player, int killCount)
    {
        // Only the four armor slots participate; clothing, backpacks and biome badges do not.
        int armorCount = 0;
        for (var slot = EquipmentSlots.Head; slot <= EquipmentSlots.Feet; slot++)
        {
            ItemValue armor = GetEquippedArmor(player, slot);
            if (armor != null && !AffixUtils.HasFixedAffixes(armor))
                armorCount++;
        }
        if (armorCount == 0)
            return;

        int selected = armorCount == 1 ? 0 : AffixUtils.rng.Next(armorCount);
        for (var slot = EquipmentSlots.Head; slot <= EquipmentSlots.Feet; slot++)
        {
            ItemValue armor = GetEquippedArmor(player, slot);
            if (armor == null || AffixUtils.HasFixedAffixes(armor) || selected-- != 0)
                continue;

            InitializeProgress(armor);
            bool upgraded = WeaponUpgrades.ApplyKillProgress(player, armor, killCount);
            armor.NotifyChanged();
            player.bPlayerEquipmentChanged = true;
            if (upgraded)
                LegendaryChallengeTracking.CheckMythicArmorChallenge(player);
            return;
        }
    }
}
