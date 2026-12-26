using System;
using UnityEngine.Scripting;

namespace WeaponAffixesProject;

[Preserve]
internal sealed class ItemActionEntryChaosAffix : BaseItemActionEntry
{
    private readonly ItemValue selectedItem;

    public ItemActionEntryChaosAffix(XUiController controller)
        : base(controller, "lblContextActionChaosAffix", "ui_game_symbol_chaos")
    {
        selectedItem = controller switch
        {
            XUiC_ItemStack stack => stack.itemStack?.itemValue?.Clone(),
            XUiC_EquipmentStack armor => armor.ItemValue?.Clone(),
            _ => null
        };
    }

    internal static bool CanReroll(XUiController controller) => controller switch
    {
        XUiC_ItemStack stack => stack.itemStack?.count == 1 &&
            (stack.StackLocation == XUiC_ItemStack.StackLocationTypes.Backpack ||
             stack.StackLocation == XUiC_ItemStack.StackLocationTypes.ToolBelt) &&
            AffixLootRolls.CanChaosReroll(stack.itemStack.itemValue),
        XUiC_EquipmentStack armor => armor.EquipSlot >= EquipmentSlots.Head && armor.EquipSlot <= EquipmentSlots.Feet &&
            AffixLootRolls.CanChaosReroll(armor.ItemValue),
        _ => false
    };

    public override void RefreshEnabled() => Enabled = true;

    public override void OnActivated()
    {
        var ui = ItemController?.xui;
        var player = GameManager.Instance?.myEntityPlayerLocal;
        if (player == null || ui?.PlayerInventory == null || selectedItem == null || !CanReroll(ItemController))
            return;

        if (ItemController is XUiC_ItemStack itemController)
            RerollInventoryItem(ui, player, itemController);
        else if (ItemController is XUiC_EquipmentStack equipmentController)
            RerollWornArmor(ui, player, equipmentController);
    }

    private void RerollInventoryItem(XUi ui, EntityPlayerLocal player, XUiC_ItemStack controller)
    {
        ItemStackGrid grid = controller.StackLocation == XUiC_ItemStack.StackLocationTypes.Backpack
            ? ui.PlayerInventory.Backpack.ItemGrid : ui.PlayerInventory.Toolbelt.ItemGrid;
        int slot = controller.SlotNumber;
        if (grid == null || slot < 0 || slot >= grid.Length)
            return;

        ItemStack source = grid[slot];
        if (source == null || source.count != 1 || !selectedItem.Equals(source.itemValue) || !selectedItem.Equals(controller.itemStack.itemValue) ||
            !TryPrepare(ui, player, source.itemValue, out var token, out var result))
            return;

        bool held = controller.StackLocation == XUiC_ItemStack.StackLocationTypes.ToolBelt && player.inventory.holdingItemIdx == slot;
        ItemValue original = source.itemValue;
        var resultStack = new ItemStack(result, source.count);
        grid.SetItem(slot, resultStack);
        ItemStack committed = grid[slot];
        if (committed?.itemValue == null || committed.itemValue.IsEmpty() ||
            committed.itemValue.type != result.type || committed.itemValue.Seed != result.Seed)
            return;
        WeaponUpgrades.ResetProgressForChaos(committed.itemValue, player);
        resultStack = committed.Clone();
        Complete(ui, player, token);
        if (held)
            ClearRerolledKillStreaks(original, player);

        AffixAssembly.RefreshInventoryItem(ui, controller, resultStack);
    }

    private void RerollWornArmor(XUi ui, EntityPlayerLocal player, XUiC_EquipmentStack controller)
    {
        ItemValue source = player.equipment?.GetSlotItem((int)controller.EquipSlot);
        if (source == null || !selectedItem.Equals(source) || !selectedItem.Equals(controller.ItemValue) ||
            !TryPrepare(ui, player, source, out var token, out var result))
            return;

        player.equipment.SetSlotItem((int)controller.EquipSlot, result);
        ui.PlayerEquipment.RefreshEquipment();

        // RefreshEquipment fires the equip events. Reset the authoritative armor
        // value after those events, and notify local equipment synchronization.
        ItemValue equipped = player.equipment.GetSlotItem((int)controller.EquipSlot);
        if (equipped == null || equipped.IsEmpty() || equipped.type != result.type || equipped.Seed != result.Seed)
            return;
        WeaponUpgrades.ResetProgressForChaos(equipped, player);
        player.bPlayerEquipmentChanged = true;
        Complete(ui, player, token);

        AffixAssembly.RefreshWornArmor(ui, controller);
    }

    private static bool TryPrepare(XUi ui, EntityPlayerLocal player, ItemValue original, out ItemValue token, out ItemValue result)
    {
        result = null;
        if (!AffixToken.TryGet(ui, player, AffixToken.Chaos, "ttChaosAffixRequiresItem", out token))
            return false;
        if (AffixLootRolls.TryCreateChaosReroll(original, player, out result))
            return true;
        GameManager.ShowTooltip(player, Localization.Get("ttChaosAffixFailed"), string.Empty, "ui_denied");
        return false;
    }

    private static void Complete(XUi ui, EntityPlayerLocal player, ItemValue token)
    {
        AffixToken.Consume(ui, token);
        ChallengeEvents.UsedToken(AffixToken.Chaos);
        GameManager.ShowTooltip(player, Localization.Get("ttChaosAffixSuccess"), string.Empty, "recipe_unlocked");
    }

    private static void ClearRerolledKillStreaks(ItemValue original, EntityPlayerLocal player)
    {
        if (original.cosmeticMods == null)
            return;
        foreach (var affix in original.cosmeticMods)
        {
            string name = affix?.ItemClass?.Name;
            if (name != null && name.Contains("KillStreak") &&
                (original.modifications == null || !Array.Exists(original.modifications, mod => mod?.ItemClass?.Name == name)))
                player.Buffs?.RemoveBuff("buff" + name);
        }
    }
}
