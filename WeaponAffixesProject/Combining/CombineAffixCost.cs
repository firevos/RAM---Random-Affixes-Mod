using System.Collections.Generic;
using System.Text;

namespace WeaponAffixesProject;

internal static class CombineAffixCost
{
    private const string TransferMythicChallengeEvent = "affixModBonusKills7";

    internal static bool CanTakeResult(XUiC_CombineGrid grid) => CheckResultCosts(grid, payCosts: false);

    internal static bool TryPayForResultPickup(XUiC_CombineGrid grid) => CheckResultCosts(grid, payCosts: true);

    private static bool CheckResultCosts(XUiC_CombineGrid grid, bool payCosts)
    {
        if (grid?.result == null || grid.result.IsEmpty())
            return true;

        XUiC_CombineWindowGroup group = grid.GetParentByType<XUiC_CombineWindowGroup>();
        int importedAffixes = CombineAffixSelectionState.CountImports(group, grid.merge2.ItemStack?.itemValue, out int importedMythicAffixes);
        if (importedAffixes <= 0)
            return true;
        XUi xui = grid.xui;
        EntityPlayerLocal player = xui?.playerUI?.entityPlayer;
        XUiM_PlayerInventory inventory = xui?.PlayerInventory;
        if (player == null || inventory == null)
            return false;
        List<ItemStack> costs = BuildCosts(grid.merge1.ItemStack?.itemValue, importedAffixes);
        List<ItemStack> missing = GetMissingCosts(inventory, costs);
        if (missing != null)
        {
            ShowMissingCost(player, xui, missing);
            return false;
        }
        if (!payCosts)
            return true;
        AffixToken.Consume(xui, costs);
        ChallengeEvents.UsedToken(AffixToken.Swap, importedAffixes);
        for (int i = 0; i < importedMythicAffixes; i++)
        {
            ChallengeEvents.UsedItem(TransferMythicChallengeEvent);
        }
        return true;
    }

    private static List<ItemStack> BuildCosts(ItemValue itemValue, int importedAffixes)
    {
        var costs = new List<ItemStack>(2);
        ItemClass swapToken = ItemClass.GetItemClass(AffixToken.Swap);
        if (swapToken != null)
            costs.Add(new ItemStack(new ItemValue(swapToken.Id), importedAffixes));
        ItemClass parts = AffixToken.FindParts(itemValue?.ItemClass?.MadeOfMaterial?.GetLocalizedMaterialName());
        if (parts != null)
            costs.Add(new ItemStack(new ItemValue(parts.Id), importedAffixes * 5));
        return costs;
    }

    private static List<ItemStack> GetMissingCosts(XUiM_PlayerInventory inventory, List<ItemStack> costs)
    {
        List<ItemStack> missing = null;
        foreach (ItemStack cost in costs)
        {
            int owned = inventory.GetItemCount(cost.itemValue);
            if (owned < cost.count)
                (missing ??= new List<ItemStack>()).Add(cost);
        }
        return missing;
    }

    private static void ShowMissingCost(EntityPlayerLocal player, XUi xui, List<ItemStack> missing)
    {
        StringBuilder costList = new StringBuilder();
        for (int i = 0; i < missing.Count; i++)
        {
            ItemStack cost = missing[i];
            if (i > 0)
                costList.Append(Localization.Get(i == missing.Count - 1 ? "ramListSeparatorFinal" : "ramListSeparator"));
            costList.Append(string.Format(Localization.Get("ramCombineMissingCostEntry"), cost.count, cost.itemValue.ItemClass.localizedName));
            xui.CollectedItemList?.AddItemStack(new ItemStack(cost.itemValue, 0));
        }
        string messageKey = missing.Count == 1 && missing[0].count == 1
            ? "ramCombineMissingCostSingle"
            : "ramCombineMissingCostPlural";
        string message = string.Format(Localization.Get(messageKey), costList);
        GameManager.ShowTooltip(player, message, string.Empty, "ui/ui_denied");
    }
}
