using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(DamageText), nameof(DamageText.Create))]
public static class DamageTextCreate
{
    private static bool Prefix(string _text)
    {
        // Vanilla formats the final damage strength as an integer before creating the text.
        return _text != "0";
    }
}
