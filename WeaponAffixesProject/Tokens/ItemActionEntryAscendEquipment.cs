using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

internal class ItemActionEntryAscendEquipment : BaseItemActionEntry
{
    private const string AscendWeaponChallengeEvent = "affixModGiantslayer7";
    private const string AscendWeaponThreeTimesChallengeEvent = "affixModBuffDuration7";
    private const int KillsPerAscension = 5; // Temporary gameplay test value; normal requirement is 5000.
    private const int BaseMaxAscensions = 3;
    private const int LegendaryMaxAscensions = 4;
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

    public override void RefreshEnabled()
    {
        base.Enabled = true;
    }

    internal static bool CanAscend(ItemValue item)
    {
        var itemClass = item?.ItemClass;
        return itemClass != null && !item.IsEmpty() &&
            !itemClass.HasAnyTags(FastTags<TagGroup.Global>.GetTag("noMods") | AffixUtils.UniqueAffixTag) &&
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
        int maxAscensions = AffixUtils.ChallengeGroupIsCompleted(player, "ram legendary")
            ? LegendaryMaxAscensions
            : BaseMaxAscensions;
        if (ascensions >= maxAscensions)
        {
            GameManager.ShowTooltip(player, string.Format(Localization.Get("ttAscendWeaponMaxAscensions"), maxAscensions), string.Empty, "ui_denied");
            return;
        }

        if (!AffixToken.TryGet(ui, player, AffixToken.Ascension, "ttAscendWeaponRequiresToken", out var token))
            return;

        item.TryGetMetadata(WeaponUpgrades.KillsMetadataKey, out float kills);
        int requiredKills = KillsPerAscension * ((int)ascensions + 1);
        if (kills < requiredKills)
        {
            GameManager.ShowTooltip(player, string.Format(Localization.Get("ttAscendWeaponRequiresKills"), requiredKills, (int)kills), string.Empty, "ui_denied");
            return;
        }

        List<int> mythicSlots = GetMythicAffixSlots(item);
        if (mythicSlots.Count == 0)
        {
            GameManager.ShowTooltip(player, Localization.Get("ttAscendWeaponRequiresMythic"), string.Empty, "ui_denied");
            return;
        }

        bool isFourthAscension = ascensions >= BaseMaxAscensions;
        int requestedUpgrades = isFourthAscension
            ? mythicSlots.Count
            : AffixUtils.GetConfiguredMaxAffixes() <= 6 ? 1 : 2;
        int ascendedAffixes = AscendMythicAffixes(item, mythicSlots, requestedUpgrades);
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
            if (newAscensions == BaseMaxAscensions)
                ChallengeEvents.UsedItem(AscendWeaponThreeTimesChallengeEvent);
        }

        if (equippedController != null)
        {
            ui.PlayerEquipment.RefreshEquipment();
            var equipmentGrid = equippedController.GetParentByType<XUiC_EquipmentStackGrid>();
            if (equipmentGrid != null)
                equipmentGrid.SetStacks(equipmentGrid.GetSlots());
            equippedController.IsDirty = true;
            equippedController.InfoWindow?.SetItemStack(equippedController, true);
            if (ui.AssembleItem?.currentEquipmentStackController == equippedController)
                AffixAssembly.Refresh(ui, equippedController.ItemStack);
        }
        else
        {
            itemController.itemStack = itemStack;
            itemController.IsDirty = true;
            itemController.InfoWindow?.SetItemStack(itemController, true);
            if (ui.AssembleItem?.CurrentItemStackController == itemController)
                AffixAssembly.Refresh(ui, itemStack);
        }
        GameManager.ShowTooltip(player, string.Format(Localization.Get("ttAscendWeaponSuccess"), ascendedAffixes, (int)ascensions + 1), string.Empty, "recipe_unlocked");
    }

    private static List<int> GetMythicAffixSlots(ItemValue item)
    {
        List<int> slots = new List<int>();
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

    private static int AscendMythicAffixes(ItemValue item, List<int> mythicSlots, int requestedUpgrades)
    {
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
            if (!(ItemClass.GetItemClass(godlikeName, false) is ItemClassModifier godlikeAffix))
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
