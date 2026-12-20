using UnityEngine;
using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class ItemActionEntryRerollAffix : BaseItemActionEntry
{
    private static float lastRerollTime = -999f;

    private const float CooldownSeconds = 1f;

    public ItemActionEntryRerollAffix(XUiController controller)
        : base(controller, "lblContextActionRerollAffix", "ui_game_symbol_reroll")
    {
    }

    public override void OnActivated()
    {
        if (!AffixAssembly.TryGetSelection(ItemController, out var part, out var parent, out var player))
            return;
        if (AffixUtils.IsGodlikeAffix(part.ItemClass))
            return;
        var ui = ItemController.xui;
        if (Time.time - lastRerollTime < CooldownSeconds)
        {
            GameManager.ShowTooltip(player, Localization.Get("ttWaitToReroll"), string.Empty, "ui_denied");
            return;
        }

        if (!AffixToken.TryGet(ui, player, AffixToken.Reroll, "ttRerollAffixRequiresItem", out var token, null)
            || !RerollAffix(parent.itemValue, part.ItemClass))
            return;

        AffixAssembly.Refresh(ui, parent);
        AffixToken.Consume(ui, token);
        lastRerollTime = Time.time;
        ChallengeEvents.UsedToken(AffixToken.Reroll);
        LegendaryChallengeTracking.CheckMythicArmorChallenge(player);
        GameManager.ShowTooltip(player, Localization.Get("ttRerollAffixSucces"), string.Empty, "recipe_unlocked");
    }

    private static bool RerollAffix(ItemValue item, ItemClass oldAffix)
    {
        if (item.cosmeticMods == null || !AffixUtils.TryGetAffixTierIndex(oldAffix.Name, out int tier))
            return false;

        int slot = -1;
        var pool = new AffixPool(item);
        for (int i = 0; i < item.cosmeticMods.Length; i++)
        {
            if (item.cosmeticMods[i]?.ItemClass is not ItemClassModifier mod)
                continue;
            pool.ExcludeFamily(mod);
            if (mod.Name == oldAffix.Name)
                slot = i;
        }

        int roll = AffixUtils.rng.Next(100);
        if (tier > 0 && roll < 35)
            tier--;
        else if (tier + 1 < AffixUtils.MaxNormallyObtainableAffixTier && roll >= 35 && roll < 60)
            tier++;

        if (slot < 0 || !pool.TrySelect(tier, out var selected))
            return false;

        AffixSystem.ReplaceAffix(item, slot, selected);
        return true;
    }
}
