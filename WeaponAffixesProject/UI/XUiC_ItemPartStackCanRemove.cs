using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(XUiC_ItemPartStack), nameof(XUiC_ItemPartStack.CanRemove))]
public static class XUiC_ItemPartStackCanRemove
{
    private static bool Prefix(XUiC_ItemPartStack __instance, ref bool __result)
        => AffixAssembly.AllowVanillaRemoval(__instance, ref __result);
}
