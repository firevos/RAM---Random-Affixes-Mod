using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class XUiC_RamAffixStack : XUiC_ReadOnlyAffixStack
{
    internal RamAffixSource AffixSource { get; private set; }

    public override void Init()
    {
        base.Init();
        SimpleClick = false;
        HiddenLock = false;
        OnScroll += HandleScroll;
    }

    private void HandleScroll(XUiController _sender, float delta)
    {
        if (delta != 0f)
            GetParentByType<XUiC_RamAffixBrowser>()?.ChangePage(delta < 0f ? 1 : -1);
    }

    public override void ToggleSelection()
    {
        if (ItemStack == null || ItemStack.IsEmpty())
            return;

        GetParentByType<XUiC_RamAffixGrid>()?.SelectSlot(SlotNumber, ItemStack);
    }

    public void SetDisplayStack(ItemStack stack, RamAffixSource source = null)
    {
        AffixSource = source;
        SetPreviewStack(stack);
        IsDirty = true;
        RefreshBindings();
    }
}
