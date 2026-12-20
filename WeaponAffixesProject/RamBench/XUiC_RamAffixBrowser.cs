using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Scripting;

namespace WeaponAffixesProject;

[Preserve]
public class XUiC_RamAffixBrowser : XUiController
{
    internal XUi Ui => xui;
    internal const int AffixesPerPage = 72;
    private const float RefreshInterval = 5f;
    private const float InitialRefreshDelay = 0.2f;

    private readonly RamAffixScan scan = new();
    private List<RamAffixSource> filtered = new();
    internal RamAffixSource SelectedSource { get; private set; }
    internal bool IsViewingSourceItem { get; private set; }
    private XUiC_RamAffixGrid affixGrid;
    private XUiC_TextInput searchInput;
    private XUiC_ItemInfoWindow itemInfoWindow;
    private XUiC_EmptyInfoWindow emptyInfoWindow;
    private float refreshTimer;
    private int currentPage;
    private RamAffixSortMode sortMode;

    public override void Init()
    {
        base.Init();
        affixGrid = GetChildByType<XUiC_RamAffixGrid>();
        TryBindSearchInput();
        FindInspectWindows();
    }

    public override void OnOpen()
    {
        base.OnOpen();
        refreshTimer = InitialRefreshDelay;
        ShowEmptyInspect();
        scan.Clear();
        filtered.Clear();
        currentPage = 0;
        sortMode = RamAffixSortMode.Rarity;
        affixGrid?.ShowPage(filtered, currentPage);
        RefreshBindings();
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        TryBindSearchInput();
        refreshTimer -= dt;
        if (refreshTimer <= 0f)
        {
            RefreshNearbyAffixes();
            refreshTimer = RefreshInterval;
        }
    }

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        switch (bindingName)
        {
            case "ramcontainers":
                value = scan.ContainerCount.ToString();
                return true;
            case "ramitems":
                value = scan.ItemCount.ToString();
                return true;
            case "ramaffixes":
                value = scan.Sources.Count.ToString();
                return true;
            case "ramhasaffixes":
                value = (scan.Sources.Count > 0).ToString().ToLowerInvariant();
                return true;
            case "ramnoaffixes":
                value = (scan.Sources.Count == 0).ToString().ToLowerInvariant();
                return true;
            case "rampage":
                value = (currentPage + 1).ToString();
                return true;
            case "rampagecount":
                value = PageCount.ToString();
                return true;
            case "ramhaspreviouspage":
                value = (currentPage > 0).ToString().ToLowerInvariant();
                return true;
            case "ramhasnextpage":
                value = (currentPage + 1 < PageCount).ToString().ToLowerInvariant();
                return true;
        }

        return base.GetBindingValueInternal(ref value, bindingName);
    }

    private void RefreshNearbyAffixes()
    {
        affixGrid ??= GetChildByType<XUiC_RamAffixGrid>();
        var game = GameManager.Instance;
        scan.Refresh(game?.World, GetScanCenter(), game?.myEntityPlayerLocal?.PersistentPlayerData);
        ApplyFilter();
        currentPage = Math.Max(0, Math.Min(currentPage, PageCount - 1));
        affixGrid?.ShowPage(filtered, currentPage);
        RefreshBindings();
    }

    internal void SelectAffix(ItemStack affixStack, RamAffixSource source, XUiC_RamAffixStack stackController = null)
    {
        FindInspectWindows();
        if (affixStack == null || affixStack.IsEmpty())
        {
            ShowEmptyInspect();
            return;
        }

        SelectedSource = source;
        IsViewingSourceItem = false;

        ShowItem(affixStack, (XUiController)stackController ?? this);
    }

    internal void ChangePage(int direction)
    {
        int newPage = Math.Max(0, Math.Min(currentPage + direction, PageCount - 1));
        if (newPage == currentPage)
            return;

        currentPage = newPage;
        affixGrid ??= GetChildByType<XUiC_RamAffixGrid>();
        affixGrid?.ShowPage(filtered, currentPage);
        ShowEmptyInspect();
        RefreshBindings();
    }

    internal void RefreshNow()
    {
        RamAffixSource previous = SelectedSource;
        RefreshNearbyAffixes();
        if (previous == null)
        {
            ShowEmptyInspect();
            return;
        }

        for (int i = 0; i < filtered.Count; i++)
        {
            RamAffixSource source = filtered[i];
            if (!ReferenceEquals(source.ParentStack, previous.ParentStack) || source.IsCosmetic != previous.IsCosmetic || source.Slot != previous.Slot)
                continue;

            currentPage = i / AffixesPerPage;
            affixGrid?.ShowPage(filtered, currentPage);
            int slot = i % AffixesPerPage;
            XUiC_RamAffixStack controller = affixGrid?.GetRamStack(slot);
            SelectAffix(controller?.ItemStack ?? new ItemStack(source.Affix, 1), source, controller);
            RefreshBindings();
            return;
        }

        ShowEmptyInspect();
    }

    internal void ShowSourceItem(ItemStack parentStack)
    {
        if (parentStack == null || parentStack.IsEmpty())
            return;

        FindInspectWindows();
        IsViewingSourceItem = true;
        ShowItem(parentStack, this);
    }

    private void ShowItem(ItemStack stack, XUiController controller)
    {
        itemInfoWindow?.SetInfo(stack.Clone(), controller, XUiC_ItemActionList.ItemActionListTypes.None);
        if (itemInfoWindow?.ViewComponent != null)
            itemInfoWindow.ViewComponent.IsVisible = true;
        if (emptyInfoWindow?.ViewComponent != null)
            emptyInfoWindow.ViewComponent.IsVisible = false;
    }

    internal void TakeSourceItem()
    {
        RamAffixSource source = SelectedSource;
        EntityPlayerLocal player = GameManager.Instance?.myEntityPlayerLocal;
        if (!IsViewingSourceItem || source?.IsCurrent != true || player == null)
            return;
        if (!xui.PlayerInventory.AddItemNoPartial(source.ParentStack.Clone(), true))
        {
            GameManager.ShowTooltip(player, Localization.Get("xuiInventoryFullForPickup"), string.Empty, "ui_denied");
            return;
        }
        source.StorageItems[source.ParentSlot] = ItemStack.Empty;
        IsViewingSourceItem = false;
        RefreshNow();
    }

    private int PageCount => Math.Max(1, (filtered.Count + AffixesPerPage - 1) / AffixesPerPage);

    private void HandleSearchChanged(XUiController sender, string text, bool isUserInput) => ResetFilter();

    private void ResetFilter()
    {
        currentPage = 0;
        ApplyFilter();
        affixGrid?.ShowPage(filtered, currentPage);
        ShowEmptyInspect();
        RefreshBindings();
    }

    private void ApplyFilter()
    {
        string query = searchInput?.Text?.Trim();
        IEnumerable<RamAffixSource> matches = scan.Sources;
        if (!string.IsNullOrEmpty(query))
            matches = matches.Where(source => source.Matches(query));

        // OrderBy is stable. Identical affixes retain their storage scan order.
        var comparer = StringComparer.OrdinalIgnoreCase;
        var ordered = sortMode == RamAffixSortMode.Type
            ? matches.OrderBy(source => AffixUtils.GetAffixBaseName(source.Name), comparer)
                     .ThenByDescending(source => source.TierIndex)
            : matches.OrderByDescending(source => source.TierIndex);

        filtered = ordered.ThenBy(source => source.Name, comparer).ToList();
    }

    private void TryBindSearchInput()
    {
        if (searchInput != null)
            return;

        searchInput = GetChildById("searchInput") as XUiC_TextInput;
        if (searchInput != null)
            searchInput.OnChangeHandler += HandleSearchChanged;
    }

    internal void SortByRarity() => SetSortMode(RamAffixSortMode.Rarity);

    internal void SortByType() => SetSortMode(RamAffixSortMode.Type);

    private void SetSortMode(RamAffixSortMode mode)
    {
        sortMode = mode;
        ResetFilter();
    }

    private void FindInspectWindows()
    {
        XUiController backpackGroup = xui?.FindWindowGroupByName("backpack");
        itemInfoWindow ??= backpackGroup?.GetChildById("itemInfoPanel") as XUiC_ItemInfoWindow;
        emptyInfoWindow ??= backpackGroup?.GetChildById("emptyInfoPanel") as XUiC_EmptyInfoWindow;
    }

    private void ShowEmptyInspect()
    {
        SelectedSource = null;
        IsViewingSourceItem = false;
        FindInspectWindows();
        if (itemInfoWindow?.ViewComponent != null)
            itemInfoWindow.ViewComponent.IsVisible = false;
        if (emptyInfoWindow?.ViewComponent != null)
            emptyInfoWindow.ViewComponent.IsVisible = true;
    }

    private Vector3i GetScanCenter()
    {
        XUiC_WorkstationWindowGroup workstation = GetParentByType<XUiC_WorkstationWindowGroup>();
        TileEntityWorkstation tileEntity = workstation?.WorkstationData?.TileEntity;
        if (tileEntity != null)
            return tileEntity.ToWorldPos();

        return xui?.playerUI?.entityPlayer?.GetBlockPosition() ?? Vector3i.zero;
    }

    private enum RamAffixSortMode
    {
        Rarity,
        Type
    }
}
