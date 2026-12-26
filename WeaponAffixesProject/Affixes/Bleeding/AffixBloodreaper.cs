using System;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixBloodreaper
{
    private const string AccelerationCVar = "$ramExsanguination";
    private const float AcceleratedDurationMultiplier = 0.5f;
    private const int AccelerationFactor = 2;
    private static readonly Func<object, object> Copy = AccessTools.MethodDelegate<Func<object, object>>(
        AccessTools.Method(typeof(object), "MemberwiseClone"));

    internal static void RecordApplication(EntityBuffs buffs, BuffValue buff, int instigatorId, bool netSync)
    {
        bool accelerated = buffs.parent is not EntityPlayer &&
            buffs.parent?.world?.GetEntity(instigatorId) is EntityPlayer player &&
            AffixSets.IsActive(player, AffixSets.Bloodreaper);
        SetAcceleration(buffs, buff, accelerated, netSync);
    }

    internal static float DurationMultiplier(EntityBuffs buffs) =>
        IsAccelerated(buffs) ? AcceleratedDurationMultiplier : 1f;

    internal static void Transfer(EntityBuffs source, EntityBuffs target, BuffValue targetBuff) =>
        SetAcceleration(target, targetBuff, IsAccelerated(source), true);

    private static bool IsAccelerated(EntityBuffs buffs) =>
        buffs.GetCustomVar(AccelerationCVar) > 0f;

    private static void SetAcceleration(EntityBuffs buffs, BuffValue buff, bool accelerated, bool netSync)
    {
        // The application resets the timer separately. Set the update rate first
        // so its CVar notification does not rescale that freshly reset timer.
        SetUpdateRate(buff, accelerated);

        float flag = accelerated ? 1f : 0f;
        if (buffs.GetCustomVar(AccelerationCVar) != flag)
            buffs.SetCustomVar(AccelerationCVar, flag, netSync);
    }

    private static bool SetUpdateRate(BuffValue buff, bool accelerated)
    {
        BuffClass definition = BuffManager.GetBuff(Bleeding.BuffName);
        int rate = accelerated ? Math.Max(1, definition.UpdateRateTicks / AccelerationFactor) : definition.UpdateRateTicks;
        if (buff.BuffClass.UpdateRateTicks == rate)
            return false;

        // The buff definition is shared by every entity. Only this application
        // should tick twice as often, including on fractional Deep Wounds durations.
        if (ReferenceEquals(buff.BuffClass, definition))
            buff.cachedBuff = (BuffClass)Copy(definition);

        buff.BuffClass.UpdateRateTicks = rate;
        return true;
    }

    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.Read))]
    private static class RestoreUpdateRate
    {
        private static void Postfix(EntityBuffs __instance)
        {
            BuffValue buff = __instance.GetBuff(Bleeding.BuffName);
            if (buff != null)
                SetUpdateRate(buff, IsAccelerated(__instance));
        }
    }

    // The marker can also arrive as a CVar network update after AddBuff.
    [HarmonyPatch(typeof(EntityBuffs), nameof(EntityBuffs.SetCustomVar))]
    private static class SyncUpdateRate
    {
        private static void Postfix(EntityBuffs __instance, string _name)
        {
            if (!string.Equals(_name, AccelerationCVar, StringComparison.OrdinalIgnoreCase))
                return;

            BuffValue buff = __instance.GetBuff(Bleeding.BuffName);
            if (buff == null)
                return;

            bool accelerated = IsAccelerated(__instance);
            // Networked CVar updates can arrive after the initial bleed started.
            if (SetUpdateRate(buff, accelerated) && buff.Started)
                Bleeding.ScaleTimer(__instance, accelerated ? AcceleratedDurationMultiplier : AccelerationFactor, false);
        }
    }
}
