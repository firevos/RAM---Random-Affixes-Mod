using System;
using System.Linq;
using UnityEngine.Scripting;

namespace WeaponAffixesProject;

[Preserve]
public sealed class XUiC_RamJournal : XUiController
{
    private const int ButtonTextPadding = 8;
    private string[] entryKeys = Array.Empty<string>();
    private XUiC_SimpleButton[] entryButtons = Array.Empty<XUiC_SimpleButton>();
    private XUiC_SimpleButton previousButton;
    private XUiC_SimpleButton nextButton;
    private XUiV_ScrollView entryScroll;
    private bool resetScrollAfterLayout;
    private int page;
    private int selectedEntry = -1;

    private int PageCount => entryButtons.Length == 0 ? 0 :
        (entryKeys.Length + entryButtons.Length - 1) / entryButtons.Length;

    public override bool ParseAttribute(string name, string value)
    {
        if (name != "entries")
            return base.ParseAttribute(name, value);

        // The journal uses the same body key and _title convention as legacy journal tips.
        entryKeys = value.Split(',').Select(key => key.Trim()).Where(key => key.Length > 0).Distinct().ToArray();
        return true;
    }

    public override void Init()
    {
        base.Init();
        entryButtons = GetChildById("entryList").GetChildrenByType<XUiC_SimpleButton>();
        previousButton = GetChildById("previousPage").GetChildByType<XUiC_SimpleButton>();
        nextButton = GetChildById("nextPage").GetChildByType<XUiC_SimpleButton>();
        entryScroll = GetChildById("entryScroll")?.ViewComponent as XUiV_ScrollView;

        for (int i = 0; i < entryButtons.Length; i++)
        {
            int row = i;
            FitButtonLabel(entryButtons[i]);
            entryButtons[i].OnPressed += (_, _) => SelectEntry(page * entryButtons.Length + row);
        }

        FitButtonLabel(previousButton);
        FitButtonLabel(nextButton);
        previousButton.OnPressed += (_, _) => ChangePage(-1);
        nextButton.OnPressed += (_, _) => ChangePage(1);
    }

    private static void FitButtonLabel(XUiC_SimpleButton button)
    {
        if (button.label is not { } label)
            return;

        // The vanilla simplebutton template doesn't expose the label's overflow mode.
        label.Overflow = UILabel.Overflow.ShrinkContent;
        label.Width = button.ViewComponent.Width - ButtonTextPadding * 2;
        label.Position = new Vector2i(ButtonTextPadding, label.Position.y);
    }

    public override void OnOpen()
    {
        base.OnOpen();
        page = 0;
        selectedEntry = entryKeys.Length > 0 ? 0 : -1;
        RefreshJournal();
    }

    public override void Update(float deltaTime)
    {
        base.Update(deltaTime);
        if (!resetScrollAfterLayout)
            return;

        // The text label must apply its new content and resize before resetting the scroll view.
        resetScrollAfterLayout = false;
        if (entryScroll != null)
        {
            entryScroll.ResetPosition();
            entryScroll.ScrollFactor = 0f;
        }
    }

    private void SelectEntry(int index)
    {
        if (index < 0 || index >= entryKeys.Length)
            return;

        selectedEntry = index;
        RefreshJournal();
    }

    private void ChangePage(int direction)
    {
        int nextPage = page + direction;
        if (nextPage < 0 || nextPage >= PageCount)
            return;

        page = nextPage;
        SelectEntry(page * entryButtons.Length);
    }

    private void RefreshJournal()
    {
        for (int i = 0; i < entryButtons.Length; i++)
        {
            int index = page * entryButtons.Length + i;
            bool hasEntry = index < entryKeys.Length;
            XUiC_SimpleButton button = entryButtons[i];
            button.ViewComponent.IsVisible = hasEntry;
            button.Enabled = hasEntry;
            button.Text = hasEntry ? Localization.Get(entryKeys[index] + "_title") : string.Empty;
            button.Button.Selected = hasEntry && selectedEntry == index;
        }

        previousButton.Enabled = page > 0;
        nextButton.Enabled = page + 1 < PageCount;
        RefreshBindingsSelfAndChildren();
        resetScrollAfterLayout = true;
    }

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        switch (bindingName)
        {
            case "ramjournaltitle":
                value = selectedEntry >= 0 ? Localization.Get(entryKeys[selectedEntry] + "_title") : string.Empty;
                return true;
            case "ramjournaltext":
                value = selectedEntry >= 0 ? Localization.Get(entryKeys[selectedEntry]) : string.Empty;
                return true;
            case "ramjournalpage":
                value = $"{(PageCount > 0 ? page + 1 : 0)}/{PageCount}";
                return true;
            default:
                return base.GetBindingValueInternal(ref value, bindingName);
        }
    }
}
