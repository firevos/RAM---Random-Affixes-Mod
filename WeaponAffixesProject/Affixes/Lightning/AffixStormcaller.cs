using System.Runtime.CompilerServices;
using HarmonyLib;

namespace WeaponAffixesProject;

internal static class AffixStormcaller
{
    private const int ExtensionSeconds = 10;
    private const int SecondsPerDamage = 5;

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.OnEntityDeath))]
    private static class ExtendStorm
    {
        private static void Prefix(EntityAlive __instance)
        {
            // Vanilla clears the killer during OnEntityDeath. Only the server
            // owns the storm schedule, and the storm is shared across the biome.
            if (__instance.deathUpdateTime != 0 || ConnectionManager.Instance?.IsServer != true ||
                __instance.entityThatKilledMe is not EntityPlayer player || player == __instance ||
                player.Buffs == null || player.world == null || WeatherManager.Instance == null ||
                player is EntityPlayerLocal local && local.shelterPercent > 0f)
                return;

            var position = player.GetBlockPosition();
            var biome = player.world.GetBiome(position.x, position.z);
            if (biome == null || !IsExposed(player.Buffs, biome.m_BiomeType) ||
                !AffixSets.IsActive(player, AffixSets.Stormcaller))
                return;

            var weather = WeatherManager.Instance.FindBiomeWeather(biome.m_Id);
            if (weather == null || weather.stormState != 2 ||
                WeatherManager.worldTime - weather.stormWorldTime >= weather.stormDuration)
                return;

            weather.stormDuration += ExtensionSeconds * GameStats.GetInt(EnumGameStats.TimeOfDayIncPerSec);
        }
    }

    private static bool IsExposed(EntityBuffs buffs, BiomeDefinition.BiomeType biome) => biome switch
    {
        BiomeDefinition.BiomeType.burnt_forest => buffs.HasBuff("buffBurnt_Storm_Stage01") || buffs.HasBuff("buffBurnt_Storm_Stage02"),
        BiomeDefinition.BiomeType.Desert => buffs.HasBuff("buffDesert_Storm_Stage01") || buffs.HasBuff("buffDesert_Storm_Stage02"),
        BiomeDefinition.BiomeType.Snow => buffs.HasBuff("buffSnow_Storm_Stage01") || buffs.HasBuff("buffSnow_Storm_Stage02"),
        BiomeDefinition.BiomeType.Wasteland => buffs.HasBuff("buffWasteland_Storm_Stage01") || buffs.HasBuff("buffWasteland_Storm_Stage02"),
        _ => false
    };

    private sealed class DamageCounter
    {
        internal int LastTick = -1;
        internal int Seconds;
    }

    private static readonly ConditionalWeakTable<EntityPlayer, DamageCounter> Counters = new();

    [HarmonyPatch(typeof(MinEventActionAddHealth), nameof(MinEventActionAddHealth.Execute))]
    private static class CapStormDamage
    {
        private static bool Prefix(MinEventActionAddHealth __instance, MinEventParams _params)
        {
            if (__instance.health >= 0 || __instance.cvarRef ||
                _params.Buff?.BuffName is not ("buffBurnt_Storm_Stage02" or "buffDesert_Storm_Stage02" or
                    "buffSnow_Storm_Stage02" or "buffWasteland_Storm_Stage02") ||
                _params.Self is not EntityPlayer player || !AffixSets.IsActive(player, AffixSets.Stormcaller))
                return true;

            // Stage 2 runs once a second. Overlapping protection effects can
            // select two AddHealth actions in the same update. Count it once.
            var counter = Counters.GetValue(player, _ => new DamageCounter());
            if (counter.LastTick != player.ticksExisted)
            {
                counter.LastTick = player.ticksExisted;
                if (++counter.Seconds == SecondsPerDamage)
                {
                    counter.Seconds = 0;
                    player.AddHealth(-1);
                }
            }
            return false;
        }
    }
}
