using System;
using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class ItemActionEntryExtractAffix : BaseItemActionEntry
{
    public ItemActionEntryExtractAffix(XUiController controller)
        : base(controller, "lblContextActionExtractAffix", "ui_game_symbol_extract")
    {
    }

    public override void RefreshEnabled()
    {
        Enabled = true;
    }

    public override void OnActivated()
    {
        if (!AffixAssembly.TryGetSelection(ItemController, out var part, out var parent, out var player))
            return;
        if (AffixUtils.IsGodlikeAffix(part.ItemClass))
            return;
        var ui = ItemController.xui;
        if (!player.inventory.CanTakeItem(part.itemStack) && !player.bag.CanTakeItem(part.itemStack))
        {
            GameManager.ShowTooltip(player, Localization.Get("xuiInventoryFullForPickup"), string.Empty, "ui_denied");
            return;
        }

        if (!AffixToken.TryGet(ui, player, AffixToken.Extraction, "ttExtractionAffixRequiresItem", out var token)
            || !AffixAssembly.TryExtract(part))
            return;

        // Vanilla clears the extracted slot. Dedicated slots also shrink by one.
        if (part is XUiC_ItemCosmeticStack && parent.itemValue.cosmeticMods is { Length: > 0 } mods)
        {
            // Preserve the existing compaction rule for sparse dedicated slots.
            if (Array.Exists(mods, mod => mod == null || mod.IsEmpty()))
            {
                var compact = new ItemValue[mods.Length - 1];
                int next = 0;
                foreach (var mod in mods)
                    if (mod != null && !mod.IsEmpty())
                        compact[next++] = mod;
                parent.itemValue.SetCosmeticMods(compact);
            }
        }

        AffixAssembly.Refresh(ui, parent);
        AffixToken.Consume(ui, token);
        GameManager.ShowTooltip(player, Localization.Get("ttExtractionAffixSucces"), string.Empty, "recipe_unlocked");
        ChallengeEvents.UsedToken(AffixToken.Extraction);
    }
}
