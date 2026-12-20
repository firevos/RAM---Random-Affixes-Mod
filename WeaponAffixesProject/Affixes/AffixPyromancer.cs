using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace WeaponAffixesProject.Affixes;

internal static class AffixPyromancer
{
    private const float ExtensionSeconds = 10f;
    private const float DamagePerSecond = 0.1f;

    private static readonly Dictionary<string, string> BurnTimers = new(StringComparer.OrdinalIgnoreCase)
    {
        { "buffBurningMolotov", "%buffBurningMolotovDuration" },
        { "buffBurningFlamingArrow", "$buffBurningFlamingArrowDuration" },
        { "buffBurningElement", "$buffBurningElementDuration" },
        { "buffHazardBurningElement", "$buffHazardBurningElementDuration" }
    };

    private sealed class DamageBudget
    {
        internal float Remaining;
        internal float Fraction;
    }

    private static readonly ConditionalWeakTable<PlayerEntityStats, DamageBudget> Budgets = new();

    internal static void BeginHealthTick(PlayerEntityStats stats, float seconds)
    {
        if (stats.m_entity is not EntityPlayer player || !AffixSets.IsActive(player, AffixSets.Pyromancer))
        {
            Budgets.Remove(stats);
            return;
        }

        DamageBudget budget = Budgets.GetValue(stats, _ => new DamageBudget());
        // All heat buffs share this budget for the current health update.
        budget.Remaining = Math.Max(0f, seconds) * DamagePerSecond;
    }

    internal static bool TryCapDamage(PlayerEntityStats stats, float damage, float resistance, out int wholeDamage)
    {
        wholeDamage = 0;
        if (!Budgets.TryGetValue(stats, out DamageBudget budget))
            return false;

        float capped = Math.Min(Math.Max(0f, damage), budget.Remaining);
        budget.Remaining = Math.Max(0f, budget.Remaining - capped);
        float accumulated = budget.Fraction + capped * resistance;
        wholeDamage = (int)(accumulated + 0.00001f);
        // Health damage is integral in the game. Carry fractions between updates.
        budget.Fraction = Math.Max(0f, accumulated - wholeDamage);
        return true;
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.OnEntityDeath))]
    private static class ExtendOnZombieKill
    {
        private static void Prefix(EntityAlive __instance)
        {
            if (ConnectionManager.Instance?.IsServer != true ||
                !__instance.HasAnyTags(FastTags<TagGroup.Global>.GetTag("zombie")) ||
                __instance.entityThatKilledMe is not EntityPlayer player ||
                !AffixSets.IsActive(player, AffixSets.Pyromancer) || player.Buffs == null)
                return;

            foreach (BuffValue buff in player.Buffs.ActiveBuffs)
            {
                if (!buff.Remove && BurnTimers.TryGetValue(buff.BuffName, out string timer))
                {
                    float remaining = player.Buffs.GetCustomVar(timer);
                    if (remaining > 0f)
                        player.Buffs.SetCustomVar(timer, remaining + ExtensionSeconds, true);
                }
            }
        }
    }
}
