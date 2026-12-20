namespace WeaponAffixesProject;

internal static class RamAffixActions
{
    private static bool CanModify(RamAffixSource source) =>
        source?.IsCurrent == true && source.ParentStack.itemValue?.ItemClass != null && source.Affix?.ItemClass != null &&
        !source.ParentStack.itemValue.ItemClass.HasAnyTags(AffixUtils.UniqueAffixTag);

    internal static bool CanUpgrade(RamAffixSource source) =>
        CanModify(source) && source.IsCosmetic &&
        AffixUtils.TryGetAffixTierIndex(source.Affix.ItemClass.Name, out int index) &&
        index + 1 < AffixUtils.MaxNormallyObtainableAffixTier;

    internal static bool CanExtract(RamAffixSource source) =>
        CanModify(source) && !AffixUtils.IsGodlikeAffix(source.Affix.ItemClass);

    internal static void Upgrade(XUiC_RamAffixBrowser browser)
    {
        var source = browser?.SelectedSource;
        var player = GameManager.Instance?.myEntityPlayerLocal;
        if (!CanUpgrade(source) || player == null ||
            !AffixToken.TryGet(browser.Ui, player, AffixToken.Upgrade, "ttUpgradeAffixRequiresItem", out var token))
            return;

        string name = source.Affix.ItemClass.Name;
        if (!AffixSystem.UpgradeAffix(source.ParentStack.itemValue, new[] { source.Slot }, ref name))
        {
            GameManager.ShowTooltip(player, Localization.Get("ttFailedToUpgrade"), string.Empty, "ui_denied");
            return;
        }

        Complete(browser, player, token, "ttUpgradeAffixSucces");
    }

    internal static void Extract(XUiC_RamAffixBrowser browser)
    {
        var source = browser?.SelectedSource;
        var player = GameManager.Instance?.myEntityPlayerLocal;
        if (!CanExtract(source) || player == null ||
            !AffixToken.TryGet(browser.Ui, player, AffixToken.Extraction, "ttExtractionAffixRequiresItem", out var token))
            return;

        if (!browser.Ui.PlayerInventory.AddItemNoPartial(new ItemStack(source.Affix.Clone(), 1), true))
        {
            GameManager.ShowTooltip(player, Localization.Get("xuiInventoryFullForPickup"), string.Empty, "ui_denied");
            return;
        }

        var parent = source.ParentStack.itemValue;
        if (source.IsCosmetic)
            AffixSystem.RemoveSlot(parent, source.Slot);
        else
            parent.SetModification(source.Slot, null);

        Complete(browser, player, token, "ttExtractionAffixSucces");
    }

    private static void Complete(XUiC_RamAffixBrowser browser, EntityPlayerLocal player, ItemValue token, string message)
    {
        AffixToken.Consume(browser.Ui, token);
        GameManager.ShowTooltip(player, Localization.Get(message), string.Empty, "recipe_unlocked");
        ChallengeEvents.UsedToken(token.ItemClass.Name);
        browser.RefreshNow();
    }
}
