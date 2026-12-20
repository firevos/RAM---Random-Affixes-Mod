using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch]
internal static class LegendaryChallengeTracking
{
    private const int RequiredArmorPieces = 4;

    private const int RequiredMythicAffixes = 25;

    private const string MythicArmorChallengeEvent = "affixModEntityDamageBase7";

    private static IEnumerable<MethodBase> TargetMethods()
    {
        return from method in AccessTools.GetDeclaredMethods(typeof(Equipment))
            where method.Name == "SetSlot" || method.Name == "SetSlotItem" || method.Name == "SetSlotItemRaw"
            select method;
    }

    private static void Postfix(Equipment __instance)
    {
        EntityPlayerLocal player = GameManager.Instance?.myEntityPlayerLocal;
        if (player?.equipment == __instance)
        {
            CheckMythicArmorChallenge(player);
        }
    }

    internal static void CheckMythicArmorChallenge(EntityPlayerLocal player)
    {
        var equipment = player?.equipment;
        if (equipment == null)
            return;

        int armorPieces = 0;
        int mythicAffixes = 0;
        for (int i = 0; i < equipment.GetSlotCount(); i++)
        {
            var item = equipment.GetSlotItem(i);
            if (item?.ItemClass != null && !item.IsEmpty() && item.ItemClass.HasAnyTags(AffixUtils.ArmorTag))
            {
                armorPieces++;
                mythicAffixes += CountMythicAffixes(item.cosmeticMods);
                mythicAffixes += CountMythicAffixes(item.modifications);
            }
        }
        if (armorPieces >= RequiredArmorPieces && mythicAffixes >= RequiredMythicAffixes)
        {
            ChallengeEvents.UsedItem(MythicArmorChallengeEvent);
        }
    }

    private static int CountMythicAffixes(ItemValue[] mods) =>
        AffixUtils.CountAffixesAtTier(mods, AffixUtils.MaxNormallyObtainableAffixTier, includeHigher: true);
}
