using System.Collections.Generic;
using WeaponAffixesProject;

public class ItemActionEntryUnlockAffix : BaseItemActionEntry
{
    private const string UnlockMythicChallengeEvent = "affixModBringItDown7";

    public ItemActionEntryUnlockAffix(XUiController controller)
        : base(controller, "lblContextActionUnlockAffix", "ui_game_symbol_unlock2")
    {
    }

    public override void RefreshEnabled()
    {
        Enabled = true;
    }

    public override void OnActivated()
    {
        if (ItemController is not XUiC_ItemStack item || !AffixUtils.IsEquipment(item.itemClass))
            return;

        var player = GameManager.Instance?.myEntityPlayerLocal;
        var ui = item.xui;
        var inventory = ui?.PlayerInventory;
        var token = ItemClass.GetItemClass(AffixToken.Unlock);
        if (player == null || inventory == null || token == null)
            return;

        var parts = GetItemFromMaterial(item.itemClass.MadeOfMaterial.GetLocalizedMaterialName());
        var costs = new List<ItemStack> { new ItemStack(new ItemValue(token.Id), 1) };
        if (parts != null)
            costs.Add(new ItemStack(new ItemValue(parts.Id), 10));

        bool missing = false;
        foreach (var cost in costs)
        {
            if (inventory.GetItemCount(cost.itemValue) >= cost.count)
                continue;
            missing = true;
            ui.CollectedItemList?.AddItemStack(new ItemStack(cost.itemValue, 0));
        }

        if (missing)
        {
            string message = parts != null
                ? string.Format(Localization.Get("ttUnlockAffixRequiresItem"), token.localizedName, parts.localizedName)
                : string.Format(Localization.Get("ttUnlockAffixRequiresItem2"), token.localizedName);
            GameManager.ShowTooltip(player, message, string.Empty, "ui/ui_denied");
            return;
        }

        int before = AffixUtils.CountAffixesAtTier(item.itemStack.itemValue.cosmeticMods, 6);
        string name = string.Empty;
        if (!UnlockAffix(ref item.itemStack, ref name))
        {
            string message = string.Format(Localization.Get("ttUnlockAffixFail"), AffixUtils.GetEffectiveMaxAffixes(player));
            GameManager.ShowTooltip(player, message, string.Empty, "ui/ui_denied");
            return;
        }

        bool unlockedMythic = AffixUtils.CountAffixesAtTier(item.itemStack.itemValue.cosmeticMods, 6) > before;
        item.ForceRefreshItemStack();
        AffixAssembly.Refresh(ui, item.itemStack, updateModel: false);
        inventory.RemoveItems(costs);
        foreach (var cost in costs)
            ui.CollectedItemList?.RemoveItemStack(cost);
        ChallengeEvents.UsedToken(AffixToken.Unlock);
        if (unlockedMythic)
            ChallengeEvents.UsedItem(UnlockMythicChallengeEvent);
        LegendaryChallengeTracking.CheckMythicArmorChallenge(player);
        GameManager.ShowTooltip(player, string.Format(Localization.Get("ttUnlockAffixSucces"), name), string.Empty, "recipe_unlocked");
    }

    public static bool UnlockAffix(ref ItemStack itemStack, ref string newAffix) =>
        AffixSystem.AddNewAffix(itemStack.itemValue, ref newAffix, true, GameManager.Instance?.myEntityPlayerLocal);

    public static ItemClass GetItemFromMaterial(string materialName)
    {
        if (!materialName.Contains("Parts") && !materialName.Contains("armor") && !materialName.Contains("MmeleeToolAllSteel"))
        {
            return null;
        }
        if (materialName.Contains("armor"))
        {
            return ItemClass.GetItemClass("armorParts", _caseInsensitive: true);
        }
        if (materialName.Contains("MmeleeToolAllSteel"))
        {
            return ItemClass.GetItemClass("meleeToolAllSteelParts", _caseInsensitive: true);
        }
        List<ItemClass> items = ItemClass.GetItemsWithTag(FastTags<TagGroup.Global>.GetTag("parts"));
        foreach (ItemClass item in items)
        {
            if (item.MadeOfMaterial.GetLocalizedMaterialName() == materialName)
            {
                return item;
            }
        }
        return null;
    }
}
