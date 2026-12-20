using System;

namespace WeaponAffixesProject;

internal static class AffixAssembly
{
    // HandleMoveToPreferredLocation calls CanRemove synchronously. Only the
    // selected controller may bypass RAM's lock, and vanilla still has a veto.
    [ThreadStatic] private static XUiC_BasePartStack extracting;

    internal static bool AllowVanillaRemoval(XUiC_BasePartStack part, ref bool result)
    {
        if (ReferenceEquals(part, extracting) || !AffixUtils.IsAffixMod(part.ItemClass))
            return true;

        result = false;
        return false;
    }

    internal static bool TryExtract(XUiC_BasePartStack part)
    {
        var previous = extracting;
        extracting = part;
        try
        {
            part.HandleMoveToPreferredLocation();
            return part.ItemStack.IsEmpty();
        }
        finally
        {
            extracting = previous;
        }
    }

    internal static bool TryGetSelection(XUiController controller, out XUiC_BasePartStack part,
        out ItemStack parent, out EntityPlayerLocal player)
    {
        part = controller as XUiC_BasePartStack;
        parent = controller?.xui?.AssembleItem?.CurrentItem;
        player = GameManager.Instance?.myEntityPlayerLocal;
        return player != null && parent?.itemValue != null && !parent.itemValue.IsEmpty()
            && part?.ItemClass?.Name.StartsWith("affixMod", StringComparison.Ordinal) == true;
    }

    internal static void Refresh(XUi xui, ItemStack itemStack, bool updateModel = true)
    {
        if (updateModel && xui.AssembleItem != null)
        {
            xui.AssembleItem.currentItem = itemStack;
            xui.AssembleItem.RefreshAssembleItem();
        }

        var assembleGroup = xui.FindWindowGroupByName("assemble");
        XUiC_ItemCosmeticStackGrid cosmeticGrid = assembleGroup?.GetChildByType<XUiC_ItemCosmeticStackGrid>();
        XUiC_AssembleWindow assembleWindow = assembleGroup?.GetChildByType<XUiC_AssembleWindow>();
        if (cosmeticGrid == null || assembleWindow == null)
            return;

        cosmeticGrid.AssembleWindow = assembleWindow;
        cosmeticGrid.CurrentItem = itemStack;
        cosmeticGrid.SetParts();
        assembleWindow.ItemStack = itemStack;
        assembleWindow.OnChanged();
    }
}
