using HarmonyLib;

namespace WeaponAffixesProject;

// Show dedicated affixes before ordinary modifiers in the preview.
[HarmonyPatch(typeof(XUiC_ItemInfoWindow), nameof(XUiC_ItemInfoWindow.SetInfo))]
public static class XUiC_ItemInfoWindowSetInfo
{
    private static void Postfix(XUiC_ItemInfoWindow __instance, ItemStack stack)
    {
        XUiC_RamBenchWindowGroup ramBench = __instance.GetParentByType<XUiC_RamBenchWindowGroup>();
        if (ramBench != null)
        {
            XUiController emptyInfo = ramBench.GetChildById("emptyInfoPanel");
            if (emptyInfo?.ViewComponent != null)
                emptyInfo.ViewComponent.IsVisible = false;
            if (__instance.ViewComponent != null)
                __instance.ViewComponent.IsVisible = true;
        }

        bool sameStack = stack.itemValue.type == __instance.itemStack.itemValue.type && stack.count == __instance.itemStack.count;
        __instance.itemStack = stack.Clone();
        bool hasItem = __instance.itemStack != null && !__instance.itemStack.IsEmpty();
        if (__instance.itemPreview == null)
        {
            return;
        }
        if (!sameStack || !stack.itemValue.Equals(__instance.itemStack.itemValue))
        {
            __instance.compareStack = ItemStack.Empty.Clone();
        }
        if (hasItem && __instance.itemStack.itemValue.modifications != null)
        {
            __instance.partList.SetMainItem(__instance.itemStack);
            var item = __instance.itemStack.itemValue;
            var cosmetics = item.cosmeticMods;
            bool showAffixes = cosmetics is { Length: > 0 } && cosmetics[0] != null && !cosmetics[0].IsEmpty();
            if (showAffixes)
                __instance.partList.SetSlots(cosmetics, 0);
            __instance.partList.SetSlots(item.modifications, showAffixes ? cosmetics.Length : 0);

            __instance.partList.ViewComponent.IsVisible = true;
        }
    }
}
