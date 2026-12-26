namespace WeaponAffixesProject;

internal class ItemActionEntryAscendEquipment : BaseItemActionEntry
{
    private const string AscendWeaponChallengeEvent = "affixModGiantslayer7";
    private const string AscendWeaponThreeTimesChallengeEvent = "affixModBuffDuration7";
    private readonly ItemValue selectedItem;

    public ItemActionEntryAscendEquipment(XUiController controller)
        : base(controller, "lblContextActionAscendWeapon", "ui_game_symbol_ascend", BaseItemActionEntry.GamepadShortCut.None, "crafting/craft_click_craft", "ui/ui_denied")
    {
        selectedItem = controller switch
        {
            XUiC_ItemStack itemStack => itemStack.itemStack?.itemValue,
            XUiC_EquipmentStack armorStack => armorStack.ItemValue,
            _ => null
        };
    }

    public override void RefreshEnabled() => Enabled = true;

    internal static bool CanAscend(ItemValue item)
    {
        var itemClass = item?.ItemClass;
        return itemClass != null && !item.IsEmpty() &&
            !itemClass.HasAnyTags(AffixUtils.NoModsTag | AffixUtils.UniqueAffixTag) &&
            itemClass.HasAnyTags(AffixUtils.WeaponTag | AffixUtils.ArmorTag);
    }

    public override void OnActivated()
    {
        var player = GameManager.Instance?.myEntityPlayerLocal;
        var ui = ItemController?.xui;
        if (player == null || ui?.PlayerInventory == null)
            return;

        var itemController = ItemController as XUiC_ItemStack;
        var equippedController = ItemController as XUiC_EquipmentStack;
        ItemStack itemStack = itemController?.itemStack;
        ItemValue item = itemStack?.itemValue;
        if (equippedController != null)
        {
            if (equippedController.EquipSlot < EquipmentSlots.Head || equippedController.EquipSlot > EquipmentSlots.Feet)
                return;
            // Equipped controllers can display a copy. Apply ascension to the current equipment slot.
            item = ArmorUpgrades.GetEquippedArmor(player, equippedController.EquipSlot);
            if (item == null || !item.Equals(equippedController.ItemValue))
                return;
        }
        if (!CanAscend(item) || !item.Equals(selectedItem))
            return;

        ItemStackGrid sourceGrid = itemController?.StackLocation switch
        {
            XUiC_ItemStack.StackLocationTypes.Backpack => ui.PlayerInventory.Backpack.ItemGrid,
            XUiC_ItemStack.StackLocationTypes.ToolBelt => ui.PlayerInventory.Toolbelt.ItemGrid,
            _ => null
        };
        if (sourceGrid != null)
        {
            int slot = itemController.SlotNumber;
            if (slot < 0 || slot >= sourceGrid.Length || sourceGrid[slot].count != itemStack.count ||
                !item.Equals(sourceGrid[slot].itemValue))
                return;
        }

        item.TryGetMetadata(WeaponUpgrades.AscensionsMetadataKey, out float ascensions);
        int maxAscensions = AffixProgression.ChallengeGroupIsCompleted(player, "ram legendary")
            ? EquipmentAscension.LegendaryMaxAscensions
            : EquipmentAscension.BaseMaxAscensions;
        if (ascensions >= maxAscensions)
        {
            GameManager.ShowTooltip(player, string.Format(Localization.Get("ttAscendWeaponMaxAscensions"), maxAscensions), string.Empty, "ui_denied");
            return;
        }

        if (!AffixToken.TryGet(ui, player, AffixToken.Ascension, "ttAscendWeaponRequiresToken", out var token))
            return;

        item.TryGetMetadata(WeaponUpgrades.KillsMetadataKey, out float kills);
        int requiredKills = EquipmentAscension.KillsPerAscension * ((int)ascensions + 1);
        if (kills < requiredKills)
        {
            string requirementKey = ArmorUpgrades.IsEligibleArmor(item) ? "ttAscendArmorRequiresXP" : "ttAscendWeaponRequiresKills";
            GameManager.ShowTooltip(player, string.Format(Localization.Get(requirementKey), requiredKills, (int)kills), string.Empty, "ui_denied");
            return;
        }

        var mythicSlots = EquipmentAscension.GetMythicAffixSlots(item);
        if (mythicSlots.Count == 0)
        {
            GameManager.ShowTooltip(player, Localization.Get("ttAscendWeaponRequiresMythic"), string.Empty, "ui_denied");
            return;
        }

        int ascendedAffixes = EquipmentAscension.AscendMythicAffixes(item, mythicSlots, ascensions);
        if (ascendedAffixes == 0)
        {
            GameManager.ShowTooltip(player, Localization.Get("ttAscendWeaponFailed"), string.Empty, "ui_denied");
            return;
        }

        WeaponUpgrades.ResetUpgradeCycleForAscension(item, player);
        float newAscensions = ascensions + 1;
        item.SetMetadata(WeaponUpgrades.AscensionsMetadataKey, newAscensions);

        item.NotifyChanged();
        if (equippedController != null)
            player.bPlayerEquipmentChanged = true;
        else if (sourceGrid != null)
            sourceGrid.SetItem(itemController.SlotNumber, itemStack);
        else
            itemController.ForceRefreshItemStack();

        AffixToken.Consume(ui, token);
        ChallengeEvents.UsedToken(AffixToken.Ascension);
        if (item.ItemClass.HasAnyTags(AffixUtils.WeaponTag))
        {
            ChallengeEvents.UsedItem(AscendWeaponChallengeEvent);
            if (newAscensions == EquipmentAscension.BaseMaxAscensions)
                ChallengeEvents.UsedItem(AscendWeaponThreeTimesChallengeEvent);
        }

        if (equippedController != null)
        {
            ui.PlayerEquipment.RefreshEquipment();
            AffixAssembly.RefreshWornArmor(ui, equippedController);
        }
        else
            AffixAssembly.RefreshInventoryItem(ui, itemController, itemStack);

        GameManager.ShowTooltip(player, string.Format(Localization.Get("ttAscendWeaponSuccess"), ascendedAffixes, (int)ascensions + 1), string.Empty, "recipe_unlocked");
    }
}
