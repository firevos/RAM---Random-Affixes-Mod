using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace WeaponAffixesProject;

internal static class LocationLootStageBonuses
{
    private static readonly FastTags<TagGroup.Global> WildernessTag = FastTags<TagGroup.Global>.Parse("ramWildernessLootStage");
    private static readonly FastTags<TagGroup.Global> MainChestTag = FastTags<TagGroup.Global>.Parse("ramPoiMainChestLootStage");
    private static readonly FastTags<TagGroup.Poi> StreetTileTag = FastTags<TagGroup.Poi>.Parse("streettile");
    private static readonly HashSet<string> MainChestLootLists = new HashSet<string>(StringComparer.Ordinal)
    {
        "hiddenStash", "reinforcedChestT1", "reinforcedChestT2", "reinforcedChestT3",
        "hardenedChestT4", "hardenedChestT5"
    };

    [ThreadStatic] private static List<PrefabInstance> nearbyPois;
    [ThreadStatic] private static OpeningContext opening;

    private sealed class OpeningContext
    {
        internal int OpenerId;
        internal bool IsPoiMainChest;
    }

    // Use the POI's horizontal footprint, including its outdoor areas and the
    // space above/below it. Native GetPOIAtPosition also filters by height.
    internal static bool IsOnPoiTile(World world, Vector3 position)
    {
        if (world == null || world.ChunkCache?.ChunkProvider == null)
            return false;

        if (nearbyPois == null)
            nearbyPois = new List<PrefabInstance>();
        nearbyPois.Clear();
        int x = Mathf.FloorToInt(position.x);
        int z = Mathf.FloorToInt(position.z);
        world.GetPOIsAtXZ(x, x, z, z, nearbyPois);
        foreach (PrefabInstance poi in nearbyPois)
        {
            // Match the native POI lookup's exclusion of street-layout tiles.
            if (poi.prefab != null && !poi.prefab.Tags.Test_AnySet(StreetTileTag))
                return true;
        }
        return false;
    }

    [HarmonyPatch(typeof(LootManager), nameof(LootManager.LootContainerOpened))]
    private static class ContainerOpening
    {
        private static void Prefix(TEFeatureStorage _tileEntity, int _entityIdThatOpenedIt, out OpeningContext __state)
        {
            __state = opening;
            opening = new OpeningContext
            {
                OpenerId = _entityIdThatOpenedIt,
                IsPoiMainChest = _tileEntity != null
                    && MainChestLootLists.Contains(_tileEntity.lootListName)
                    && IsOnPoiTile(GameManager.Instance.World, _tileEntity.ToWorldPos().ToVector3())
            };
        }

        private static void Finalizer(OpeningContext __state)
        {
            // Scope the chest bonus to this opening, including exceptions and
            // nested openings. MinEventContext.TileEntity can otherwise linger.
            opening = __state;
        }
    }

    [HarmonyPatch(typeof(EntityPlayer), nameof(EntityPlayer.GetLootStage))]
    private static class LootStageCalculation
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo original = AccessTools.Method(typeof(EffectManager), nameof(EffectManager.GetValue));
            MethodInfo replacement = AccessTools.Method(typeof(LocationLootStageBonuses), nameof(GetLootStageValue));
            int replaced = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(original))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    replaced++;
                }
                yield return instruction;
            }
            if (replaced == 0)
                throw new InvalidOperationException("RAM could not find EntityPlayer.GetLootStage's effect calculation.");
        }
    }

    private static float GetLootStageValue(PassiveEffects effect, ItemValue item, float originalValue,
        EntityAlive entity, Recipe recipe, FastTags<TagGroup.Global> tags, bool calcEquipment,
        bool calcHoldingItem, bool calcProgression, bool calcBuffs, bool calcChallenges,
        int craftingTier, bool useMods, bool useDurability)
    {
        if (effect == PassiveEffects.LootStage && entity is EntityPlayer player && player.world != null)
        {
            if (!IsOnPoiTile(player.world, player.position))
                tags |= WildernessTag;
            if (opening != null && opening.OpenerId == player.entityId && opening.IsPoiMainChest)
                tags |= MainChestTag;
        }

        // Keep vanilla's modifiers, rounding, biome caps and global multiplier.
        return EffectManager.GetValue(effect, item, originalValue, entity, recipe, tags,
            calcEquipment, calcHoldingItem, calcProgression, calcBuffs, calcChallenges,
            craftingTier, useMods, useDurability);
    }
}
