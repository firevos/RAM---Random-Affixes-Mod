using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WeaponAffixesProject;

public sealed class ConsoleCmdRamUnique : ConsoleCmdAbstract
{
    public override string[] getCommands() => new[] { "ramunique" };
    public override string getDescription() => "Spawns a RAM unique with its loot quality and fixed affixes.";
    public override string getHelp() =>
        "Usage: ramunique <item ID or displayed name>\n" +
        "       ramunique list\n" +
        "Drops one fully initialized unique at your player's position.";

    public override void Execute(List<string> parameters, CommandSenderInfo senderInfo)
    {
        var game = GameManager.Instance;
        var world = game?.World;
        if (world == null || ItemClass.list == null)
        {
            SdtdConsole.Instance.Output("Load a world before using ramunique.");
            return;
        }

        if (parameters.Count == 0)
        {
            SdtdConsole.Instance.Output(getHelp());
            return;
        }

        var uniques = ItemClass.list.Where(item => item != null && item.HasQuality &&
            AffixUtils.IsEquipment(item) && item.HasAnyTags(AffixUtils.UniqueAffixTag)).ToArray();

        string query = string.Join(" ", parameters);
        if (string.Equals(query, "list", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var item in uniques.OrderBy(item => item.GetLocalizedItemName(), StringComparer.OrdinalIgnoreCase))
                SdtdConsole.Instance.Output($"{item.GetLocalizedItemName()} ({item.Name})");
            return;
        }

        var itemClass = uniques.FirstOrDefault(item => string.Equals(item.Name, query, StringComparison.OrdinalIgnoreCase));
        if (itemClass == null)
        {
            var matches = uniques.Where(item => string.Equals(item.GetLocalizedItemName(), query, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
            {
                SdtdConsole.Instance.Output("No unambiguous unique found. Use ramunique list to find its item ID.");
                return;
            }
            itemClass = matches[0];
        }

        EntityPlayer player = senderInfo.RemoteClientInfo != null
            ? world.GetEntity(senderInfo.RemoteClientInfo.entityId) as EntityPlayer
            : world.GetPrimaryPlayer();
        if (player == null)
        {
            SdtdConsole.Instance.Output("Run ramunique from the console of a player in the world.");
            return;
        }

        var unique = AffixLootRolls.CreateUniqueLootItem(itemClass, player.GetLootStage(0f, 0f));
        if (unique.IsEmpty() || unique.cosmeticMods == null || unique.cosmeticMods.Length == 0 ||
            unique.cosmeticMods.Any(mod => mod == null || mod.IsEmpty()))
        {
            SdtdConsole.Instance.Output($"Could not initialize all fixed affixes for {itemClass.Name}.");
            return;
        }

        game.ItemDropServer(new ItemStack(unique, 1), player.GetPosition(), Vector3.zero, -1, 60f, false);
        SdtdConsole.Instance.Output($"Dropped {itemClass.GetLocalizedItemName()} (quality {unique.Quality}, {unique.cosmeticMods.Length} affixes).");
    }
}
