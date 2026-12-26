using System;
using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class XUiC_CombineAffixStack : XUiC_ReadOnlyAffixStack
{
    private XUiC_CombineWindowGroup windowGroupCache;
    private XUiC_CombineGrid grid;
    private bool useItemB;
    private int affixSlot;
    private int lastType = int.MinValue;
    private bool lastFixedAffixes;
    private bool refreshingDisplayStack;

    public override void Init()
    {
        base.Init();
        SimpleClick = true;
        IsDirty = true;
    }

    public override void OnClose()
    {
        base.OnClose();
        windowGroupCache = null;
        grid = null;
    }

    public override void Update(float _dt)
    {
        base.Update(_dt);
        RefreshAffixStack();
    }

    public override void ToggleSelection()
    {
        var sourceItem = GetSourceItem();
        var affix = GetAffix(sourceItem);
        if (affix == null || AffixUtils.HasFixedAffixes(sourceItem) ||
            useItemB && CombineAffixSelectionState.IsGodlikeAffix(affix))
            return;

        CombineAffixSelectionState.Toggle(Group, affixSlot, useItemB);
        RefreshSelectionBindings(Group, affixSlot);

        grid.Merge_SlotChangedEvent(0, grid.merge1.ItemStack);
    }

    public override void setItemStack(ItemStack stack)
    {
        if (refreshingDisplayStack)
            SetPreviewStack(stack);
    }

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        if (bindingName == "selectionbordercolor" &&
            CombineAffixSelectionState.IsSelected(Group, affixSlot, useItemB))
        {
            value = "222,206,163,255";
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
        int maxAffixes = AffixProgression.GetConfiguredMaxAffixes();
        if (ViewComponent != null)
            ViewComponent.IsVisible = affixSlot < maxAffixes;

        var sourceItem = GetSourceItem();
        var newAffix = GetAffix(sourceItem);
        bool fixedAffixes = AffixUtils.HasFixedAffixes(sourceItem);
        if (newAffix == null || fixedAffixes ||
            useItemB && CombineAffixSelectionState.IsGodlikeAffix(newAffix))
        {
            CombineAffixSelectionState.ClearIfSelected(Group, affixSlot, useItemB);
        }

        int type = newAffix?.type ?? 0;
        if (!IsDirty && type == lastType && fixedAffixes == lastFixedAffixes)
            return;

        lastType = type;
        lastFixedAffixes = fixedAffixes;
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
        int maxAffixes = AffixProgression.GetConfiguredMaxAffixes();
        foreach (var stack in group.GetChildrenByType<XUiC_CombineAffixStack>())
        {
            if (stack.affixSlot != slot || stack.ViewComponent == null)
                continue;

            stack.RefreshBindings();
            stack.ViewComponent.IsVisible = slot < maxAffixes;
        }
    }

    // All chooser slots share a grid. Avoid walking the window tree on every frame.
    private XUiC_CombineWindowGroup Group => windowGroupCache ??= GetParentByType<XUiC_CombineWindowGroup>();

    private ItemValue GetAffix(ItemValue item)
    {
        var mod = CombineAffixSelectionState.GetSlot(item, affixSlot);
        return mod != null && !mod.IsEmpty() && AffixUtils.IsAffixMod(mod.ItemClass) ? mod : null;
    }

    private ItemValue GetSourceItem()
    {
        grid ??= Group?.GetChildByType<XUiC_CombineGrid>();
        if (grid == null)
            return null;

        var stack = useItemB ? grid.merge2.ItemStack : grid.merge1.ItemStack;
        if (stack == null || stack.IsEmpty())
            return null;

        return stack.itemValue;
    }
}
