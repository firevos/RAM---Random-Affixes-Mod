using UnityEngine.Scripting;

namespace WeaponAffixesProject;

[Preserve]
public abstract class XUiC_RamAffixButton : XUiController
{
    private bool bound;
    protected virtual bool BindChildButton => false;

    public override void Init()
    {
        base.Init();
        if (bound)
            return;

        Bind(this);
        if (BindChildButton && GetChildById("button") is XUiController child)
            Bind(child);
        bound = true;
    }

    private void Bind(XUiController control)
    {
        control.OnPress += OnButtonPressed;
        control.OnMouseUpDown += OnButtonMouseUpDown;
    }

    private void OnButtonPressed(XUiController sender, int mouseButton) => Pressed(mouseButton);

    private void OnButtonMouseUpDown(XUiController sender, bool isDown)
    {
        if (!isDown)
            Pressed(0);
    }

    public override void Pressed(int mouseButton)
    {
        if (mouseButton == 0 && GetParentByType<XUiC_RamAffixBrowser>() is XUiC_RamAffixBrowser browser)
            Activate(browser);
    }

    protected abstract void Activate(XUiC_RamAffixBrowser browser);
}
