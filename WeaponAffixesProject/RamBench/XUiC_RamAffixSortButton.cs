using UnityEngine.Scripting;

namespace WeaponAffixesProject;

[Preserve]
public abstract class XUiC_RamAffixSortButton : XUiC_RamAffixButton
{
    protected abstract bool SortByType { get; }

    protected override void Activate(XUiC_RamAffixBrowser browser)
    {
        if (SortByType)
            browser.SortByType();
        else
            browser.SortByRarity();
    }
}

[Preserve]
public sealed class XUiC_RamAffixRaritySortButton : XUiC_RamAffixSortButton
{
    protected override bool SortByType => false;
}

[Preserve]
public sealed class XUiC_RamAffixTypeSortButton : XUiC_RamAffixSortButton
{
    protected override bool SortByType => true;
}
