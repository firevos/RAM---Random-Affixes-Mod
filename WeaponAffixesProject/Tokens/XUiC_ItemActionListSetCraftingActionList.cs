using System;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(XUiC_ItemActionList), nameof(XUiC_ItemActionList.SetCraftingActionList))]
public static class XUiC_ItemActionListSetCraftingActionList
{
    private static void Postfix(XUiC_ItemActionList __instance, XUiController itemController)
    {
        try
        {
            switch (itemController)
            {
                case XUiC_RamAffixBrowser browser when browser.IsViewingSourceItem:
                    __instance.AddActionListEntry(new RamTakeSourceItemAction(browser));
                    break;
                case XUiC_RamAffixBrowser browser:
                    AddBenchActions(__instance, browser);
                    break;
                case XUiC_RamAffixStack stack:
                    AddBenchActions(__instance, stack.GetParentByType<XUiC_RamAffixBrowser>());
                    break;
                case XUiC_ItemStack equipment:
                    AddEquipmentActions(__instance, equipment);
                    break;
                case XUiC_EquipmentStack wornArmor when ArmorUpgrades.IsEligibleArmor(wornArmor.ItemValue):
                    if (ItemActionEntryAscendEquipment.CanAscend(wornArmor.ItemValue))
                        __instance.AddActionListEntry(new ItemActionEntryAscendEquipment(wornArmor));
                    if (ItemActionEntryChaosAffix.CanReroll(wornArmor))
                        __instance.AddActionListEntry(new ItemActionEntryChaosAffix(wornArmor));
                    break;
                case XUiC_ItemCosmeticStack or XUiC_ItemPartStack:
                    AddPartActions(__instance, (XUiC_BasePartStack)itemController);
                    break;
            }
        }
        catch (Exception ex)
        {
            if (RamDebug.Enabled)
                Log.Out($"[RAM] Failed to add item actions: {ex}");
        }
    }

    private static void AddBenchActions(XUiC_ItemActionList list, XUiC_RamAffixBrowser browser)
    {
        var source = browser?.SelectedSource;
        if (source?.ParentStack != null)
            list.AddActionListEntry(new RamShowInstalledItemAction(browser));
        if (RamAffixActions.CanExtract(source))
            list.AddActionListEntry(new RamExtractAffixAction(browser));
        if (RamAffixActions.CanUpgrade(source))
            list.AddActionListEntry(new RamUpgradeAffixAction(browser));
    }

    private static void AddEquipmentActions(XUiC_ItemActionList list, XUiC_ItemStack controller)
    {
        var item = controller.itemStack?.itemValue?.ItemClass;
        if (!AffixUtils.IsEquipment(item) || item.HasAnyTags(FastTags<TagGroup.Global>.GetTag("noMods"))
            || item.HasAnyTags(AffixUtils.UniqueAffixTag))
            return;

        list.AddActionListEntry(new ItemActionEntryUnlockAffix(controller));
        if (ItemActionEntryChaosAffix.CanReroll(controller))
            list.AddActionListEntry(new ItemActionEntryChaosAffix(controller));
        if (ItemActionEntryAscendEquipment.CanAscend(controller.itemStack?.itemValue))
            list.AddActionListEntry(new ItemActionEntryAscendEquipment(controller));
    }

    private static void AddPartActions(XUiC_ItemActionList list, XUiC_BasePartStack controller)
    {
        var parent = list.xui?.AssembleItem?.CurrentItem;
        var mod = controller.ItemStack?.itemValue?.ItemClass;
        if (parent?.itemValue == null || parent.IsEmpty() || parent.itemValue.IsEmpty()
            || mod?.Name.StartsWith("affixMod", StringComparison.Ordinal) != true)
            return;

        bool dedicated = controller is XUiC_ItemCosmeticStack;
        if (dedicated && parent.itemValue.ItemClass.HasAnyTags(AffixUtils.UniqueAffixTag))
            return;

        if (!AffixUtils.IsGodlikeAffix(mod))
        {
            if (dedicated)
                list.AddActionListEntry(new ItemActionEntryRerollAffix(controller));
            list.AddActionListEntry(new ItemActionEntryExtractAffix(controller));
        }
        if (dedicated)
            list.AddActionListEntry(new ItemActionEntryUpgradeAffix(controller));
    }
}
