using HarmonyLib;

namespace WeaponAffixesProject.HarmonyPatches;

[HarmonyPatch(typeof(XUiC_CombineGrid), nameof(XUiC_CombineGrid.Merge_SlotChangedEvent))]
internal static class CombineGridOverwrite
{
    private static bool Prefix(XUiC_CombineGrid __instance)
    {
        var first = __instance.merge1.ItemStack;
        var second = __instance.merge2.ItemStack;
        if (first.IsEmpty() || second.IsEmpty() || first.itemValue.type != second.itemValue.type)
        {
            __instance.SetResult(ItemStack.Empty);
            return false;
        }

        if (first.itemValue.HasMods() && second.itemValue.HasMods())
        {
            __instance.SetResult(ItemStack.Empty);
            string message = string.Format(Localization.Get("ttCombineRemoveMods"), 0);
            GameManager.ShowTooltip(__instance.xui.playerUI.entityPlayer, message, string.Empty, "ui_denied");
            return false;
        }

        var group = __instance.GetParentByType<XUiC_CombineWindowGroup>();
        var preview = first.Clone();
        preview.itemValue.MergeBest(second.itemValue);
        preview.itemValue.SetCosmeticMods(CombineAffixSelectionState.BuildResultAffixes(group, first.itemValue, second.itemValue));
        preview.itemValue.Meta = 0;
        __instance.SetResult(preview);
        return false;
    }
}
