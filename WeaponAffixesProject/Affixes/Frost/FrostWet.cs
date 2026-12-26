using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

public sealed class FrostWet : RequirementBase
{
    // Match EntityPlayerLocal.ShelterCheckSkyUp's terrain and shelter collision layers.
    private const int ShelterMask = 1073807360;
    private const float ShelterRayDistance = 253f;
    private const float ShelterRayHeight = 0.62f;

    public override bool IsValid(MinEventParams eventParams)
    {
        EntityAlive target = eventParams.Self;
        if (target == null)
            return false;

        // EntityAlive only reports immersion. The player's shelter check isn't run for zombies.
        if (target.GetWetnessRate() > 0f)
            return true;
        if (target.world == null || WeatherManager.Instance == null)
            return false;

        Vector3i position = target.GetBlockPosition();
        if (!IsRaining(target, position))
            return false;

        if (target.world.GetChunkFromWorldPos(position) is not Chunk chunk)
            return false;

        Vector3 shelterPosition = target.GetPosition() + Vector3.up * ShelterRayHeight;
        if (chunk.IsOpenSkyAbove(position.x & 15, Mathf.FloorToInt(shelterPosition.y), position.z & 15))
            return true;

        // The height map includes vegetation and other blocks that may not shelter an entity.
        return !Physics.Raycast(shelterPosition - Origin.position, Vector3.up,
            ShelterRayDistance, ShelterMask, QueryTriggerInteraction.Ignore);
    }

    private static bool IsRaining(EntityAlive target, Vector3i position)
    {
        var manager = WeatherManager.Instance;
        float currentRain = manager.GetCurrentRainfallPercent();
        if (WeatherManager.forceRain >= 0f)
            return currentRain > 0f;

        // Particle weather uses the entity's standing biome; the blended weather can
        // still be raining during a transition in that same biome.
        var biome = target.biomeStandingOn ?? target.world.GetBiome(position.x, position.z);
        var currentBiome = WeatherManager.currentWeather?.biomeDefinition;
        if (currentRain > 0f && (biome == null || currentBiome == null ||
            biome.m_BiomeType == currentBiome.m_BiomeType))
            return true;

        if (biome == null)
            return false;

        var weather = manager.FindBiomeWeather(biome.m_Id) ?? manager.FindBiomeWeather(biome.m_BiomeType);
        return weather?.rainParam?.value > 0f;
    }
}
