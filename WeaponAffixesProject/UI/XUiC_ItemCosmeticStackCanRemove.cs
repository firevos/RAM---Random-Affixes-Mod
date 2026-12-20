using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(XUiC_ItemCosmeticStack), nameof(XUiC_ItemCosmeticStack.CanRemove))]
public static class XUiC_ItemCosmeticStackCanRemove
{
    private static bool Prefix(XUiC_ItemCosmeticStack __instance, ref bool __result)
        => AffixAssembly.AllowVanillaRemoval(__instance, ref __result);
}
