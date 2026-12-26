using UnityEngine.Scripting;

namespace WeaponAffixesProject;

// A preview is selectable, but vanilla inventory operations must never move its contents.
[Preserve]
public abstract class XUiC_ReadOnlyAffixStack : XUiC_ItemStack
{
    public override void Init()
    {
        base.Init();
        AllowDropping = false;
    }

    public abstract void ToggleSelection();

    public override void HandleClickComplete() => ToggleSelection();
    public override bool CanSwap(ItemStack stack) => false;
    public override void SwapItem() { }
    public override void HandleDropOne() { }
    public override void setItemStack(ItemStack stack) { }

    protected void SetPreviewStack(ItemStack stack) => base.setItemStack(stack);

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        switch (bindingName)
        {
            case "hasitemtypeicon":
            case "isfavorite":
            case "isQuickSwap":
                value = "false";
                return true;
            case "locktypeicon":
            case "stacklockicon":
                value = string.Empty;
                return true;
        }

        return base.GetBindingValueInternal(ref value, bindingName);
    }
}
