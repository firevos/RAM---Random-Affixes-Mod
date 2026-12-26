using HarmonyLib;

namespace WeaponAffixesProject;

[HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.OnEntityDeath))]
public static class EntityAliveOnEntityDeath
{
    public static void Postfix(EntityAlive __instance)
    {
        if (RamDebug.Enabled)
            Log.Out($"'{__instance.LocalizedEntityName}'");
        if (!__instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("zombie"))) return;

        var player = GameManager.Instance?.myEntityPlayerLocal;
        if (player == null) return;

        ItemValue heldItem = player.inventory?.holdingItemItemValue;
        if (heldItem == null || heldItem.IsEmpty())
        {
            ArmorUpgrades.OnZombieKilled(player, 1);
            return;
        }

        // The killing hit can occur while the firing action is still running.
        int killCount = AffixBonusKills.CheckBonusKills(__instance, player, heldItem);
        GameManager.Instance.StartCoroutine(ApplyKillEffectsAfterShot(player, heldItem, killCount));
        ArmorUpgrades.OnZombieKilled(player, killCount);
    }

    private static System.Collections.IEnumerator ApplyKillEffectsAfterShot(EntityPlayerLocal player, ItemValue heldItem, int killCount)
    {
        yield return null;
        if (player == null || heldItem == null || heldItem.IsEmpty())
            yield break;

        KillChallenges.Record(heldItem);
        WeaponUpgrades.OnEntityDeathWeaponUpgrades(player, heldItem, killCount);
        AffixIncreaseBuffDuration.IncreaseBuffDurationAffix(player, heldItem);
    }
}
