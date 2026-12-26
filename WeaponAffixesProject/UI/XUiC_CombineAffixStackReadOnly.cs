using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(XUiC_ItemStack))]
public static class XUiC_CombineAffixStackReadOnly
{
    [HarmonyPatch(nameof(XUiC_ItemStack.HandleClickComplete))]
    [HarmonyPrefix]
    public static bool HandleClickCompletePrefix(XUiC_ItemStack __instance)
    {
        if (__instance is not XUiC_ReadOnlyAffixStack preview)
            return true;

        preview.ToggleSelection();
        return false;
    }

    [HarmonyPatch(nameof(XUiC_ItemStack.HandleMoveToPreferredLocation))]
    [HarmonyPrefix]
    public static bool HandleMoveToPreferredLocationPrefix(XUiC_ItemStack __instance)
        => HandleClickCompletePrefix(__instance);

    [HarmonyPatch(nameof(XUiC_ItemStack.HandlePartialStackPickup))]
    [HarmonyPrefix]
    public static bool HandlePartialStackPickupPrefix(XUiC_ItemStack __instance)
        => __instance is not XUiC_ReadOnlyAffixStack;

    [HarmonyPatch(nameof(XUiC_ItemStack.HandleStackSwap))]
    [HarmonyPrefix]
    public static bool HandleStackSwapPrefix(XUiC_ItemStack __instance)
        => HandlePartialStackPickupPrefix(__instance);
}
