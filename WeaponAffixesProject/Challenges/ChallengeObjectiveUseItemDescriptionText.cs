using Challenges;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(ChallengeObjectiveUseItem), "get_DescriptionText")]
public static class ChallengeObjectiveUseItemDescriptionText
{
    public static void Postfix(ChallengeObjectiveUseItem __instance, ref string __result)
    {
        __result = __instance.Owner?.ChallengeClass?.Name switch
        {
            "getoneaffix" => "Kill With Any Affix",
            "upgradeoneaffix" or "upgradefifteenaffixes" => "Upgrade Any Affix",
            "getoneaffixrare" => "Kill With Any Rare Affix",
            "unlockoneaffix" => "Unlock Any Affix",
            "getthreeaffixes" => "Kill With 3 Affixes",
            "upgradeepicaffix" => "Upgrade to Epic Affix",
            "upgrademythicaffix" or "upgradetenmythicaffix" => "Upgrade to Mythic Affix",
            "getfiveaffixes" => "Kill With 6 Affixes",
            "upgradefifteentimes" => "Upgrade 1 Weapon 15 times",
            "getelevenaffixes" => "Kill With 11 Affixes",
            "getfivemythicaffixes" => "Kill with 5+ Mythic Affixes",
            "spendhundredtokens" => "Spend Any Affix Token",
            "weartwentyfivemythicaffixes" => "Wear 25+ Mythic Affixes",
            "ascendweapon" => "Ascend Any Weapon",
            "ascendweaponthreetimes" => "Ascend One Weapon 3 Times",
            "transferfivemythicaffixes" => "Transfer Mythic Affix",
            "unlockmythicwithtoken" => "Unlock a Mythic Affix",
            "findnaturalmythicaffixes" => "Find " + AffixProgression.GetNaturalMythicChallengeRequirement() + " Natural Mythic Affixes",
            _ => __result
        };
    }
}
