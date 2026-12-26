using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponAffixesProject;

internal sealed class AffixSetDefinition
{
    internal readonly FastTags<TagGroup.Global> MemberTag;
    internal readonly string BuffName;

    internal AffixSetDefinition(string memberTag, string buffName)
    {
        MemberTag = FastTags<TagGroup.Global>.Parse(memberTag);
        BuffName = buffName;
    }
}

internal static class AffixSets
{
    private const int RequiredFamilies = 5;

    internal static readonly AffixSetDefinition LootGoblin = new AffixSetDefinition(
        "ramSetLootGoblin", "buffRamSetLootGoblin");

    internal static readonly AffixSetDefinition Debilitator = new AffixSetDefinition(
        "ramSetDebilitator", "buffRamSetDebilitator");
    internal static readonly AffixSetDefinition Pyromancer = new AffixSetDefinition(
        "ramSetPyromancer", "buffRamSetPyromancer");
    internal static readonly AffixSetDefinition Stormcaller = new AffixSetDefinition(
        "ramSetStormcaller", "buffRamSetStormcaller");
    internal static readonly AffixSetDefinition Bloodreaper = new AffixSetDefinition(
        "ramSetBloodreaper", "buffRamSetBloodreaper");
    internal static readonly AffixSetDefinition Cryomancer = new AffixSetDefinition(
        "ramSetCryomancer", "buffRamSetCryomancer");

    private static readonly AffixSetDefinition[] Definitions = { LootGoblin, Debilitator, Pyromancer, Stormcaller, Bloodreaper, Cryomancer };

    private static float nextRefresh;

    internal static void Register()
    {
        ModEvents.UnityUpdate.RegisterHandler(Update);
    }

    internal static bool IsActive(EntityPlayer player, AffixSetDefinition definition)
    {
        return player != null && !player.IsDead() && CountMembers(player, definition) >= RequiredFamilies;
    }

    internal static int CountMembers(EntityPlayer player, AffixSetDefinition definition)
    {
        HashSet<string> families = null;
        var equipment = player?.equipment;
        if (equipment != null)
        {
            int slots = equipment.GetSlotCount();
            for (int i = 0; i < slots; i++)
            {
                ItemValue armor = equipment.GetSlotItem(i);
                if (armor?.ItemClass?.HasAnyTags(AffixUtils.ArmorTag) == true)
                    AddMembers(armor, definition, ref families);
            }
        }

        ItemValue held = player?.inventory?.holdingItemItemValue;
        if (held?.ItemClass?.HasAnyTags(AffixUtils.WeaponTag | AffixUtils.ToolTag) == true)
            AddMembers(held, definition, ref families);

        return families?.Count ?? 0;
    }

    private static void AddMembers(ItemValue item, AffixSetDefinition definition, ref HashSet<string> families)
    {
        AddMembers(item.modifications, definition, ref families);
        AddMembers(item.cosmeticMods, definition, ref families);
    }

    private static void AddMembers(ItemValue[] mods, AffixSetDefinition definition, ref HashSet<string> families)
    {
        if (mods == null)
            return;

        foreach (ItemValue mod in mods)
        {
            ItemClass itemClass = mod?.ItemClass;
            // Read the item's Tags property. ItemClassModifier.HasAnyTags
            // checks its separate modifier_tags used for installation conflicts.
            if (itemClass == null || mod.IsEmpty() || !itemClass.ItemTags.Test_AnySet(definition.MemberTag) ||
                !AffixUtils.IsAffixMod(itemClass))
                continue;

            families ??= new HashSet<string>(StringComparer.Ordinal);
            families.Add(AffixUtils.GetAffixBaseName(itemClass.Name));
        }
    }

    internal static void Refresh(EntityPlayer player)
    {
        if (player?.Buffs == null)
            return;

        foreach (AffixSetDefinition definition in Definitions)
        {
            bool active = IsActive(player, definition);
            bool hasBuff = player.Buffs.HasBuff(definition.BuffName);
            if (active && !hasBuff)
                player.Buffs.AddBuff(definition.BuffName);
            else if (!active && hasBuff)
                player.Buffs.RemoveBuff(definition.BuffName);
        }
    }

    private static void Update(ref ModEvents.SUnityUpdateData data)
    {
        float now = Time.realtimeSinceStartup;
        if (now < nextRefresh)
            return;

        nextRefresh = now + 0.5f;
        EntityPlayerLocal player = GameManager.Instance?.myEntityPlayerLocal;
        if (player != null && player.IsSpawned())
            Refresh(player);
    }
}
