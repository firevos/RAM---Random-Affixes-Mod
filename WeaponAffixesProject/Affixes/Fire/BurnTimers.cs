using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

// Vanilla stores these durations in CVars, including a percent-prefixed Molotov timer.
internal static class BurnTimers
{
    internal const string Molotov = "buffBurningMolotov";
    internal const string FlamingArrow = "buffBurningFlamingArrow";
    internal const string Element = "buffBurningElement";

    private static readonly Dictionary<string, (string CVar, float Seconds)> Timers = new(StringComparer.OrdinalIgnoreCase)
    {
        [Molotov] = ("%buffBurningMolotovDuration", 16f),
        [FlamingArrow] = ("$buffBurningFlamingArrowDuration", 14f),
        [Element] = ("$buffBurningElementDuration", 10f)
    };

    internal static bool TryGet(string name, out (string CVar, float Seconds) timer) =>
        Timers.TryGetValue(name, out timer);
}
