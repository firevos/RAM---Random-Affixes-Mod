using System;
using System.Collections.Generic;
using System.Linq;

namespace WeaponAffixesProject;

internal enum RamAffixSortMode { Rarity, Type }

internal sealed class RamAffixScan
{
    private const int ScanRadius = 20;
    internal List<RamAffixSource> Sources { get; } = new();
    internal int ContainerCount { get; private set; }
    internal int ItemCount { get; private set; }

    internal List<RamAffixSource> Filter(string query, RamAffixSortMode sortMode)
    {
        IEnumerable<RamAffixSource> matches = Sources;
        if (!string.IsNullOrEmpty(query))
            matches = matches.Where(source => source.Matches(query));

        // OrderBy is stable. Identical affixes retain their storage scan order.
        var comparer = StringComparer.OrdinalIgnoreCase;
        var ordered = sortMode == RamAffixSortMode.Type
            ? matches.OrderBy(source => AffixUtils.GetAffixBaseName(source.Name), comparer)
                     .ThenByDescending(source => source.TierIndex)
            : matches.OrderByDescending(source => source.TierIndex);

        return ordered.ThenBy(source => source.Name, comparer).ToList();
    }

    internal void Clear()
    {
        Sources.Clear();
        ContainerCount = 0;
        ItemCount = 0;
    }

    internal void Refresh(World world, Vector3i center, PersistentPlayerData playerData)
    {
        Clear();
        if (world == null || playerData == null)
            return;

        var claimOwner = world.GetLandClaimOwner(center, playerData);
        if (claimOwner != EnumLandClaimOwner.Self && claimOwner != EnumLandClaimOwner.Ally)
            return;

        int minChunkX = World.toChunkXZ(center.x - ScanRadius);
        int maxChunkX = World.toChunkXZ(center.x + ScanRadius);
        int minChunkZ = World.toChunkXZ(center.z - ScanRadius);
        int maxChunkZ = World.toChunkXZ(center.z + ScanRadius);
        int radiusSquared = ScanRadius * ScanRadius;

        for (int chunkX = minChunkX; chunkX <= maxChunkX; chunkX++)
        {
            for (int chunkZ = minChunkZ; chunkZ <= maxChunkZ; chunkZ++)
            {
                Chunk chunk = world.GetChunkSync(chunkX, chunkZ) as Chunk;
                if (chunk == null)
                    continue;

                List<TileEntity> tileEntities = chunk.GetTileEntities().list;
                for (int i = 0; i < tileEntities.Count; i++)
                {
                    TileEntity tileEntity = tileEntities[i];
                    if (tileEntity == null || !tileEntity.TryGetSelfOrFeature<TEFeatureStorage>(out TEFeatureStorage storage))
                        continue;
                    if (storage.ItemGrid == null || !storage.ItemGrid.PlayerOwned)
                        continue;

                    Vector3i storagePos = storage.ToWorldPos();
                    int dx = storagePos.x - center.x;
                    int dz = storagePos.z - center.z;
                    if (dx * dx + dz * dz > radiusSquared)
                        continue;
                    if (!IsInSameLandClaimArea(world, center, storagePos, playerData, claimOwner))
                        continue;

                    ContainerCount++;
                    CollectAffixes(storage.ItemGrid);
                }
            }
        }
    }

    private static bool IsInSameLandClaimArea(World world, Vector3i benchPosition, Vector3i storagePosition, PersistentPlayerData playerData, EnumLandClaimOwner claimOwner)
    {
        if (world.GetLandClaimOwner(storagePosition, playerData) != claimOwner)
            return false;

        // Land-claim regions do not overlap. Confirming a continuous claimed path
        // between the bench and container prevents a nearby, separate claim from
        // being treated as part of this bench's claim area.
        int steps = Math.Max(Math.Abs(storagePosition.x - benchPosition.x), Math.Abs(storagePosition.z - benchPosition.z));
        for (int step = 1; step < steps; step++)
        {
            Vector3i sample = new Vector3i(
                benchPosition.x + (storagePosition.x - benchPosition.x) * step / steps,
                benchPosition.y,
                benchPosition.z + (storagePosition.z - benchPosition.z) * step / steps);
            if (world.GetLandClaimOwner(sample, playerData) != claimOwner)
                return false;
        }

        return true;
    }

    private void CollectAffixes(ItemStackGrid storedItems)
    {
        for (int i = 0; i < storedItems.Length; i++)
        {
            ItemStack stack = storedItems[i];
            if (stack == null || stack.IsEmpty() || stack.itemValue == null)
                continue;

            ItemCount++;
            CollectAffixes(stack.itemValue.cosmeticMods, stack, storedItems, i, true);
            CollectAffixes(stack.itemValue.modifications, stack, storedItems, i, false);
        }
    }

    private void CollectAffixes(ItemValue[] mods, ItemStack parent, ItemStackGrid storageItems, int parentSlot, bool cosmetic)
    {
        if (mods == null)
            return;

        for (int i = 0; i < mods.Length; i++)
        {
            ItemValue mod = mods[i];
            if (mod == null || mod.IsEmpty() || !AffixUtils.IsAffixMod(mod.ItemClass))
                continue;

            Sources.Add(new RamAffixSource
            {
                ParentStack = parent,
                StorageItems = storageItems,
                ParentSlot = parentSlot,
                IsCosmetic = cosmetic,
                Slot = i,
                Affix = mod
            });
        }
    }
}
