using System.Collections.Generic;

namespace WeaponAffixesProject;

// Shared by the assembly window and RAM bench. Charge only after the item change succeeds.
internal static class AffixToken
{
    internal const string Extraction = "affixExtractionToken";
    internal const string Upgrade = "affixUpgradeToken";
    internal const string Reroll = "affixRerollToken";
    internal const string Swap = "affixSwapToken";
    internal const string Unlock = "affixUnlockToken";
    internal const string Chaos = "affixChaosToken";
    internal const string Ascension = "affixAscensionToken";

    internal static bool TryGet(XUi ui, EntityPlayerLocal player, string name, string missingKey,
        out ItemValue token, string sound = "ui_denied")
    {
        token = null;
        var item = ItemClass.GetItemClass(name);
        if (item == null || ui?.PlayerInventory == null)
            return false;

        token = new ItemValue(item.Id);
        if (ui.PlayerInventory.GetItemCount(token) > 0)
            return true;

        ui.CollectedItemList?.AddItemStack(new ItemStack(token, 0));
        GameManager.ShowTooltip(player, string.Format(Localization.Get(missingKey), item.localizedName), string.Empty, sound);
        return false;
    }

    internal static void Consume(XUi ui, ItemValue token)
    {
        ui.PlayerInventory.RemoveItems(new List<ItemStack> { new ItemStack(token, 1) });
        ui.CollectedItemList?.RemoveItemStack(new ItemStack(token, 1));
    }
}
