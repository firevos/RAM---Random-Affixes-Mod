using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponAffixesProject;

internal sealed class AffixSetDefinition
{
    internal readonly FastTags<TagGroup.Global> MemberTag;
    internal readonly string BuffName;
    internal readonly int RequiredCount;

    internal AffixSetDefinition(string memberTag, string buffName, int requiredCount)
    {
        MemberTag = FastTags<TagGroup.Global>.Parse(memberTag);
        BuffName = buffName;
        RequiredCount = requiredCount;
    }
}

internal static class AffixSets
{
    internal static readonly AffixSetDefinition LootGoblin = new AffixSetDefinition(
        "ramSetLootGoblin", "buffRamSetLootGoblin", 5);

    internal static readonly AffixSetDefinition Debilitator = new AffixSetDefinition(
        "ramSetDebilitator", "buffRamSetDebilitator", 4);
    internal static readonly AffixSetDefinition Pyromancer = new AffixSetDefinition(
        "ramSetPyromancer", "buffRamSetPyromancer", 4);

    private static readonly AffixSetDefinition[] Definitions = { LootGoblin, Debilitator, Pyromancer };

    private static float nextRefresh;

    internal static void Register()
    {
        ModEvents.UnityUpdate.RegisterHandler(Update);
    }

    internal static bool IsActive(EntityPlayer player, AffixSetDefinition definition)
    {
        return player != null && !player.IsDead() && CountMembers(player, definition) >= definition.RequiredCount;
    }

    internal static int CountMembers(EntityPlayer player, AffixSetDefinition definition)
    {
        var families = new HashSet<string>(StringComparer.Ordinal);
        if (player?.equipment != null)
        {
            for (int i = 0; i < player.equipment.GetSlotCount(); i++)
            {
                ItemValue armor = player.equipment.GetSlotItem(i);
                if (armor?.ItemClass?.HasAnyTags(AffixUtils.ArmorTag) == true)
                    AddMembers(armor, definition, families);
            }
        }

        ItemValue held = player?.inventory?.holdingItemItemValue;
        if (held?.ItemClass?.HasAnyTags(AffixUtils.WeaponTag | AffixUtils.ToolTag) == true)
            AddMembers(held, definition, families);

        return families.Count;
    }

    private static void AddMembers(ItemValue item, AffixSetDefinition definition, HashSet<string> families)
    {
        AddMembers(item.modifications, definition, families);
        AddMembers(item.cosmeticMods, definition, families);
    }

    private static void AddMembers(ItemValue[] mods, AffixSetDefinition definition, HashSet<string> families)
    {
        if (mods == null)
            return;

        foreach (ItemValue mod in mods)
        {
            ItemClass itemClass = mod?.ItemClass;
            // Read the item's Tags property. ItemClassModifier.HasAnyTags
            // checks its separate modifier_tags used for installation conflicts.
            if (itemClass != null && !mod.IsEmpty() && itemClass.ItemTags.Test_AnySet(definition.MemberTag) && AffixUtils.IsAffixMod(itemClass))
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
