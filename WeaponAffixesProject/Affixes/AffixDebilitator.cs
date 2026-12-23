using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace WeaponAffixesProject;

internal static class AffixDebilitator
{
    private const float SpreadRange = 10f;
    private const double SpreadChance = 0.5;
    private static readonly FastTags<TagGroup.Global> HostileTags = FastTags<TagGroup.Global>.Parse("zombie,bandit");

    // Dismemberment is an immediate effect and has no duration to transfer.
    private static readonly HashSet<string> Debuffs = new(StringComparer.OrdinalIgnoreCase)
    {
        "buffInjuryCrippled01", "buffShocked", "buffInjuryStunned03",
        "buffInjurySlow", "buffInjuryKnockdown01", "buffInjuryBleeding",
        "buffBurningMolotov", "buffBurningFlamingArrow", "buffBurningElement"
    };

    private static readonly Dictionary<string, string> Timers = new(StringComparer.OrdinalIgnoreCase)
    {
        { "buffInjuryBleeding", "$bleedDuration" },
        { "buffBurningMolotov", "%buffBurningMolotovDuration" },
        { "buffBurningFlamingArrow", "$buffBurningFlamingArrowDuration" },
        { "buffBurningElement", "$buffBurningElementDuration" }
    };

    [ThreadStatic] private static bool spreading;

    internal static bool IsSpreading => spreading;

    private sealed class TransferredTimer
    {
        internal string Name;
        internal float Remaining;
    }

    private static readonly ConditionalWeakTable<BuffValue, TransferredTimer> TransferredTimers = new();

    // AddBuff queues the start event for the next buff tick. Vanilla initializes
    // CVar durations during that event, so restore the transferred time afterward.
    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.FireEvent),
        new[] { typeof(MinEventTypes), typeof(BuffClass), typeof(MinEventParams) })]
    private static class RestoreTransferredTimer
    {
        private static void Prefix(EntityBuffs __instance, MinEventTypes _eventType, BuffClass _buffClass,
            out TransferredTimer __state)
        {
            __state = null;
            if (_eventType != MinEventTypes.onSelfBuffStart)
                return;

            BuffValue buff = __instance.GetBuff(_buffClass.Name);
            if (buff != null && TransferredTimers.TryGetValue(buff, out __state))
            {
                __state.Remaining = __instance.GetCustomVar(__state.Name);
                TransferredTimers.Remove(buff);
            }
        }

        private static void Postfix(EntityBuffs __instance, TransferredTimer __state)
        {
            if (__state != null)
                __instance.SetCustomVar(__state.Name, __state.Remaining, true);
        }
    }

    private static bool CanRefresh(string name) =>
        !string.Equals(name, "buffShocked", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(name, "buffInjuryStunned03", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(name, "buffInjuryKnockdown01", StringComparison.OrdinalIgnoreCase);

    private static float DefaultTimer(string name) => name.ToLowerInvariant() switch
    {
        "buffinjurybleeding" => 20f,
        "buffburningmolotov" => 16f,
        "buffburningflamingarrow" => 14f,
        "buffburningelement" => 10f,
        _ => 0f
    };

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.AddBuff),
        new[] { typeof(string), typeof(Vector3i), typeof(int), typeof(bool), typeof(bool), typeof(float), typeof(string) })]
    private static class RefreshOnNewDebuff
    {
        private static void Prefix(EntityBuffs __instance, string _name, out bool __state)
        {
            __state = !spreading && Debuffs.Contains(_name) && !__instance.HasBuff(_name);
        }

        private static void Postfix(EntityBuffs __instance, string _name, int _instigatorId,
            bool __state, EntityBuffs.BuffStatus __result)
        {
            if (!__state || (int)__result != 0 || ConnectionManager.Instance?.IsServer != true ||
                __instance.parent?.world?.GetEntity(_instigatorId) is not EntityPlayer player ||
                !AffixSets.IsActive(player, AffixSets.Debilitator))
                return;

            foreach (BuffValue buff in __instance.ActiveBuffs)
            {
                string name = buff.BuffName;
                if (string.Equals(name, _name, StringComparison.OrdinalIgnoreCase) || !Debuffs.Contains(name) || !CanRefresh(name))
                    continue;

                if (Timers.TryGetValue(name, out string timer))
                    __instance.SetCustomVar(timer, Math.Max(__instance.GetCustomVar(timer), DefaultTimer(name)), true);
                else if (buff.BuffClass.DurationMax > 0f)
                    buff.DurationInTicks = 0;
            }
        }
    }

    // ClientKill calls this before firing death events that remove the victim's debuffs.
    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.OnDeath))]
    private static class SpreadOnKill
    {
        private static void Prefix(EntityBuffs __instance, EntityAlive _entityThatKilledMe)
        {
            EntityAlive victim = __instance.parent;
            if (ConnectionManager.Instance?.IsServer != true || victim?.world == null ||
                _entityThatKilledMe is not EntityPlayer player ||
                !AffixSets.IsActive(player, AffixSets.Debilitator))
                return;

            bool hasDebuff = false;
            foreach (BuffValue buff in __instance.ActiveBuffs)
                if (!buff.Remove && !buff.Invalid && Debuffs.Contains(buff.BuffName))
                    hasDebuff = true;

            if (!hasDebuff || AffixUtils.rng.NextDouble() >= SpreadChance)
                return;

            Vector3 position = victim.GetPosition();
            // Passing the dead victim makes the game filter by collision with it.
            // Query all nearby living entities and exclude the victim explicitly.
            var nearby = victim.world.GetLivingEntitiesInBounds(null,
                new Bounds(position, Vector3.one * (SpreadRange * 2f)));
            EntityAlive nearest = null;
            float distance = SpreadRange * SpreadRange;
            foreach (EntityAlive entity in nearby)
            {
                if (entity == victim || entity.IsDead() || !entity.HasAnyTags(HostileTags))
                    continue;

                float candidate = entity.GetDistanceSq(position);
                if (candidate < distance)
                {
                    nearest = entity;
                    distance = candidate;
                }
            }

            if (nearest?.Buffs == null)
                return;

            // Transfer remaining time. Avoid reapplying existing hard crowd control.
            spreading = true;
            try
            {
                foreach (BuffValue buff in __instance.ActiveBuffs)
                {
                    string name = buff.BuffName;
                    if (buff.Remove || buff.Invalid || !Debuffs.Contains(name) || nearest.Buffs.HasBuff(name))
                        continue;

                    string timer;
                    bool timedByCVar = Timers.TryGetValue(name, out timer);
                    float remaining = timedByCVar ? __instance.GetCustomVar(timer) :
                        buff.BuffClass.DurationMax - buff.DurationInSeconds;
                    if (remaining <= 0f)
                        continue;

                    if (string.Equals(name, "buffInjuryBleeding", StringComparison.OrdinalIgnoreCase))
                        nearest.Buffs.SetCustomVar("bleedCounter", Math.Max(1f, __instance.GetCustomVar("bleedCounter")), true);

                    if ((int)nearest.Buffs.AddBuff(name, player.entityId) != 0)
                        continue;

                    BuffValue applied = nearest.Buffs.GetBuff(name);
                    if (applied == null)
                        continue;

                    if (string.Equals(name, "buffInjuryBleeding", StringComparison.OrdinalIgnoreCase))
                        AffixHemorrhage.TransferBonus(__instance, nearest.Buffs);

                    if (timedByCVar)
                    {
                        nearest.Buffs.SetCustomVar(timer, remaining, true);
                        if (!applied.Started)
                            TransferredTimers.Add(applied, new TransferredTimer { Name = timer });
                    }
                    else
                        applied.DurationInTicks = (uint)Math.Max(0f, (applied.BuffClass.DurationMax - remaining) * 20f);
                }
            }
            finally
            {
                spreading = false;
            }
        }
    }
}
