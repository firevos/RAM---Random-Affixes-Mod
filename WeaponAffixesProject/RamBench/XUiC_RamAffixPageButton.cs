using UnityEngine.Scripting;

namespace WeaponAffixesProject;

[Preserve]
public abstract class XUiC_RamAffixPageButton : XUiC_RamAffixButton
{
    protected override bool BindChildButton => true;
    protected abstract int Direction { get; }

    protected override void Activate(XUiC_RamAffixBrowser browser) => browser.ChangePage(Direction);
}

[Preserve]
public sealed class XUiC_RamAffixPreviousPageButton : XUiC_RamAffixPageButton
{
    protected override int Direction => -1;
}

[Preserve]
public sealed class XUiC_RamAffixNextPageButton : XUiC_RamAffixPageButton
{
    protected override int Direction => 1;
}
