using System;
using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class XUiC_CombineAffixStack : XUiC_ItemStack
{
    private bool useItemB;
    private int affixSlot;
    private int lastType = int.MinValue;
    private bool refreshingDisplayStack;

    public override void Init()
    {
        base.Init();
        AllowDropping = false;
        SimpleClick = true;
        IsDirty = true;
    }

    public override void Update(float _dt)
    {
        base.Update(_dt);
        RefreshAffixStack();
    }

    public override bool CanSwap(ItemStack _itemStack)
    {
        return false;
    }

    public override void HandleClickComplete()
    {
        ToggleSelection();
    }

    public void ToggleSelection()
    {
        var group = GetCombineWindowGroup();
        var grid = group?.GetChildByType<XUiC_CombineGrid>();
        var affix = GetAffix(grid);
        if (affix == null || useItemB && CombineAffixSelectionState.IsGodlikeAffix(affix))
            return;

        CombineAffixSelectionState.Toggle(group, affixSlot, useItemB);
        RefreshSelectionBindings(group, affixSlot);

        grid.Merge_SlotChangedEvent(0, grid.merge1.ItemStack);
    }

    public override void SwapItem()
    {
    }

    public override void HandleDropOne()
    {
    }

    public override void setItemStack(ItemStack stack)
    {
        if (refreshingDisplayStack)
            base.setItemStack(stack);
    }

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        switch (bindingName)
        {
            case "hasitemtypeicon":
            case "isfavorite":
            case "isQuickSwap":
                value = "false";
                return true;
            case "selectionbordercolor":
                if (CombineAffixSelectionState.IsSelected(GetCombineWindowGroup(), affixSlot, useItemB))
                {
                    value = "222,206,163,255";
                    return true;
                }
                break;
            case "locktypeicon":
            case "stacklockicon":
                value = string.Empty;
                return true;
        }

        return base.GetBindingValueInternal(ref value, bindingName);
    }

    public override bool ParseAttribute(string name, string value)
    {
        switch (name)
        {
            case "affix_source":
                useItemB = value.Equals("B", StringComparison.OrdinalIgnoreCase);
                return true;
            case "affix_slot":
                int.TryParse(value, out affixSlot);
                return true;
            case "prefix_id":
                if (TryParseSlotKey(value))
                    return true;
                break;
        }

        return base.ParseAttribute(name, value);
    }

    private bool TryParseSlotKey(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length < 2)
            return false;

        char source = char.ToUpperInvariant(value[0]);
        if (source != 'A' && source != 'B')
            return false;
        if (!int.TryParse(value.Substring(1), out int slot))
            return false;

        useItemB = source == 'B';
        affixSlot = slot;
        return true;
    }

    private void RefreshAffixStack()
    {
        int maxAffixes = AffixUtils.GetConfiguredMaxAffixes();
        if (ViewComponent != null)
            ViewComponent.IsVisible = affixSlot < maxAffixes;

        var group = GetCombineWindowGroup();
        var newAffix = GetAffix(group?.GetChildByType<XUiC_CombineGrid>());
        if (newAffix == null || useItemB && CombineAffixSelectionState.IsGodlikeAffix(newAffix))
        {
            CombineAffixSelectionState.ClearIfSelected(group, affixSlot, useItemB);
        }

        int type = newAffix?.type ?? 0;
        if (!IsDirty && type == lastType)
            return;

        lastType = type;
        refreshingDisplayStack = true;
        try
        {
            ItemStack = type == 0 ? ItemStack.Empty.Clone() : new ItemStack(newAffix.Clone(), 1);
        }
        finally
        {
            refreshingDisplayStack = false;
        }
        IsDirty = false;
        RefreshBindings();
    }

    private static void RefreshSelectionBindings(XUiC_CombineWindowGroup group, int slot)
    {
        int maxAffixes = AffixUtils.GetConfiguredMaxAffixes();
        foreach (var stack in group.GetChildrenByType<XUiC_CombineAffixStack>())
        {
            if (stack.affixSlot != slot || stack.ViewComponent == null)
                continue;

            stack.RefreshBindings();
            stack.ViewComponent.IsVisible = slot < maxAffixes;
        }
    }

    private ItemValue GetAffix(XUiC_CombineGrid grid)
    {
        if (grid == null)
            return null;

        var stack = useItemB ? grid.merge2.ItemStack : grid.merge1.ItemStack;
        if (stack == null || stack.IsEmpty())
            return null;

        var mod = CombineAffixSelectionState.GetSlot(stack.itemValue, affixSlot);
        return mod != null && !mod.IsEmpty() && AffixUtils.IsAffixMod(mod.ItemClass) ? mod : null;
    }

    private XUiC_CombineWindowGroup GetCombineWindowGroup() => GetParentByType<XUiC_CombineWindowGroup>();
}
