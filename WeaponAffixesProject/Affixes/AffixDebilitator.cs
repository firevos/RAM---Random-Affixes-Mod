using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using WeaponAffixesProject.Affixes.Frost;

namespace WeaponAffixesProject;

internal static class AffixDebilitator
{
    private const float SpreadRange = 10f;
    private const double SpreadChance = 0.5;
    private static readonly FastTags<TagGroup.Global> HostileTags = FastTags<TagGroup.Global>.Parse("zombie,bandit");
    private static readonly FastTags<TagGroup.Global> ZombieTag = FastTags<TagGroup.Global>.GetTag("zombie");

    // Dismemberment is an immediate effect and has no duration to transfer.
    private static readonly HashSet<string> Debuffs = new(StringComparer.OrdinalIgnoreCase)
    {
        "buffInjuryCrippled01", AffixConductivity.Shock, "buffInjuryStunned03",
        "buffInjurySlow", "buffInjuryKnockdown01", Bleeding.BuffName,
        BurnTimers.Molotov, BurnTimers.FlamingArrow, BurnTimers.Element, FrostDamage.BuffName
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
        !string.Equals(name, AffixConductivity.Shock, StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(name, "buffInjuryStunned03", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(name, "buffInjuryKnockdown01", StringComparison.OrdinalIgnoreCase);

    private static bool TryGetTimer(string name, out (string CVar, float Seconds) timer)
    {
        if (!string.Equals(name, Bleeding.BuffName, StringComparison.OrdinalIgnoreCase))
            return BurnTimers.TryGet(name, out timer);

        timer = (Bleeding.Timer, 20f);
        return true;
    }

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

                if (TryGetTimer(name, out var timer))
                {
                    float seconds = name.Equals(Bleeding.BuffName, StringComparison.OrdinalIgnoreCase)
                        ? timer.Seconds * AffixBloodreaper.DurationMultiplier(__instance)
                        : timer.Seconds;
                    __instance.SetCustomVar(timer.CVar, Math.Max(__instance.GetCustomVar(timer.CVar), seconds), true);
                }
                else if (buff.BuffClass.DurationMax > 0f)
                {
                    if (name.Equals(FrostDamage.BuffName, StringComparison.OrdinalIgnoreCase))
                        AffixCryomancer.Refresh(__instance, buff);
                    else
                        buff.DurationInTicks = 0;
                }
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

            if (!HasDebuff(__instance) || AffixUtils.rng.NextDouble() >= SpreadChance)
                return;

            var target = FindNearestHostile(victim);
            if (target?.Buffs == null)
                return;

            spreading = true;
            try
            {
                foreach (BuffValue buff in __instance.ActiveBuffs)
                    Transfer(__instance, target, player, buff);
            }
            finally
            {
                spreading = false;
            }
        }

        private static bool HasDebuff(EntityBuffs buffs)
        {
            foreach (BuffValue buff in buffs.ActiveBuffs)
                if (!buff.Remove && !buff.Invalid && Debuffs.Contains(buff.BuffName))
                    return true;
            return false;
        }

        private static EntityAlive FindNearestHostile(EntityAlive victim)
        {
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
            return nearest;
        }

        private static void Transfer(EntityBuffs source, EntityAlive target, EntityPlayer player, BuffValue buff)
        {
            string name = buff.BuffName;
            var buffs = target.Buffs;
            if (buff.Remove || buff.Invalid || !Debuffs.Contains(name) || buffs.HasBuff(name))
                return;

            bool frost = string.Equals(name, FrostDamage.BuffName, StringComparison.OrdinalIgnoreCase);
            if (frost && (!target.HasAnyTags(ZombieTag) || buffs.HasBuff("buffIsOnFire")))
                return;

            bool timedByCVar = TryGetTimer(name, out var timer);
            float remaining = timedByCVar ? source.GetCustomVar(timer.CVar) :
                buff.BuffClass.DurationMax - buff.DurationInSeconds;
            if (remaining <= 0f)
                return;

            bool bleeding = string.Equals(name, Bleeding.BuffName, StringComparison.OrdinalIgnoreCase);
            if (bleeding)
                buffs.SetCustomVar(Bleeding.Counter, Math.Max(1f, source.GetCustomVar(Bleeding.Counter)), true);

            // Preserve Deep Freeze's maximum without extending the remaining time again.
            float duration = frost ? buff.BuffClass.DurationMax : -1f;
            if ((int)buffs.AddBuff(name, player.entityId, _buffDuration: duration) != 0)
                return;

            BuffValue applied = buffs.GetBuff(name);
            if (applied == null)
                return;

            if (bleeding)
            {
                AffixHemorrhage.TransferBonus(source, buffs);
                AffixBloodreaper.Transfer(source, buffs, applied);
            }
            else if (frost)
                AffixBitterCold.TransferBonus(source, buffs);

            if (timedByCVar)
            {
                buffs.SetCustomVar(timer.CVar, remaining, true);
                if (!applied.Started)
                    TransferredTimers.Add(applied, new TransferredTimer { Name = timer.CVar });
            }
            else
            {
                applied.DurationInTicks = (uint)Math.Max(0f, (applied.BuffClass.DurationMax - remaining) * 20f);
                if (frost)
                    AffixCryomancer.StartTransferredFrost(buffs, applied, player);
            }
        }
    }
}
