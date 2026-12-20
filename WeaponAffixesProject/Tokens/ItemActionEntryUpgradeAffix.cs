using System;

namespace WeaponAffixesProject;

internal class ItemActionEntryUpgradeAffix : BaseItemActionEntry
{
    public ItemActionEntryUpgradeAffix(XUiController controller)
        : base(controller, "lblContextActionUpgradeAffix", "ui_game_symbol_upgrade")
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
        var ui = ItemController.xui;
        if (!AffixToken.TryGet(ui, player, AffixToken.Upgrade, "ttUpgradeAffixRequiresItem", out var token))
            return;

        var item = parent.itemValue;
        string name = part.ItemClass.Name;
        int slot = item.cosmeticMods == null ? -1 : Array.FindIndex(item.cosmeticMods, mod => mod?.ItemClass?.Name == name);
        if (slot < 0 || !AffixSystem.UpgradeAffix(item, new[] { slot }, ref name))
        {
            GameManager.ShowTooltip(player, Localization.Get("ttFailedToUpgrade"), string.Empty, "ui_denied");
            return;
        }

        AffixAssembly.Refresh(ui, parent);
        if (WeaponUpgrades.RecordTokenUpgrade(item, player))
            ui.AssembleItem.RefreshAssembleItem();

        AffixToken.Consume(ui, token);
        GameManager.ShowTooltip(player, Localization.Get("ttUpgradeAffixSucces"), string.Empty, "recipe_unlocked");
        ChallengeEvents.UsedToken(AffixToken.Upgrade);
        LegendaryChallengeTracking.CheckMythicArmorChallenge(player);
    }
}
