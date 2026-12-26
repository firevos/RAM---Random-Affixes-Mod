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

    internal static void Consume(XUi ui, ItemValue token) =>
        Consume(ui, new[] { new ItemStack(token, 1) });

    internal static void Consume(XUi ui, IList<ItemStack> costs)
    {
        ui.PlayerInventory.RemoveItems(costs);
        for (int i = 0; i < costs.Count; i++)
            ui.CollectedItemList?.RemoveItemStack(costs[i]);
    }

    // Unlock and combine use the same material mapping, with different quantities.
    internal static ItemClass FindParts(string materialName)
    {
        if (string.IsNullOrEmpty(materialName))
            return null;
        if (materialName.Contains("armor"))
            return ItemClass.GetItemClass("armorParts", _caseInsensitive: true);
        if (materialName.Contains("MmeleeToolAllSteel"))
            return ItemClass.GetItemClass("meleeToolAllSteelParts", _caseInsensitive: true);
        if (!materialName.Contains("Parts"))
            return null;

        foreach (var item in ItemClass.GetItemsWithTag(FastTags<TagGroup.Global>.GetTag("parts")))
            if (item.MadeOfMaterial.GetLocalizedMaterialName() == materialName)
                return item;
        return null;
    }
}
