namespace WeaponAffixesProject;

internal static class AffixBloodHarvest
{
    private static readonly FastTags<TagGroup.Global> ChestTag = FastTags<TagGroup.Global>.GetTag("armorChest");

    internal static void Heal(EntityPlayer player, float stacks)
    {
        ItemValue chest = player.equipment?.GetSlotItem((int)EquipmentSlots.Chest);
        if (chest == null || chest.IsEmpty() || !chest.ItemClass.HasAnyTags(ChestTag))
            return;

        int healPerStack = 0;
        foreach (int tier in AffixUtils.GetAllAffixesFromItem(chest, "bloodharvest"))
            healPerStack += tier switch { 6 => 1, 7 => 2, _ => 0 };

        Stat health = player.Stats.Health;
        if (healPerStack > 0 && health.Value > 0f)
            health.Value += stacks * healPerStack;
    }
}
