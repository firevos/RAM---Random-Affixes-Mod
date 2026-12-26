using HarmonyLib;

namespace WeaponAffixesProject;

// Show dedicated affixes before ordinary modifiers in the preview.
[HarmonyPatch(typeof(XUiC_ItemInfoWindow), nameof(XUiC_ItemInfoWindow.SetInfo))]
public static class XUiC_ItemInfoWindowSetInfo
{
    private static void Postfix(XUiC_ItemInfoWindow __instance)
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

        // Vanilla already cloned the stack, handled comparison and displayed cosmetic
        // slot zero. Only the remaining slots need a different layout for RAM.
        var stack = __instance.itemStack;
        if (__instance.itemPreview == null || stack == null || stack.IsEmpty())
            return;

        var item = stack.itemValue;
        var cosmetics = item.cosmeticMods;
        if (item.modifications == null || cosmetics is not { Length: > 1 } ||
            cosmetics[0] == null || cosmetics[0].IsEmpty())
            return;

        var parts = __instance.partList;
        int capacity = parts.GetItemStackControllers().Length;
        int slot = 1;
        for (; slot < capacity && slot < cosmetics.Length; slot++)
            parts.SetPart(cosmetics[slot], slot);
        for (int i = 0; slot < capacity; slot++, i++)
            parts.SetPart(i < item.modifications.Length ? item.modifications[i] : null, slot);
    }
}
