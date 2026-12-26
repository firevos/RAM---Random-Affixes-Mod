using UnityEngine;
using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class XUiC_ArmorKillsUpgrades : XUiController
{
    private const int ArmorSlotCount = (int)EquipmentSlots.Feet - (int)EquipmentSlots.Head + 1;
    private static readonly string[] TitleKeys =
    {
        "ramHeadArmorKills", "ramChestArmorKills", "ramHandsArmorKills", "ramFeetArmorKills"
    };
    private readonly EquipmentSlots[] displayedSlots = new EquipmentSlots[ArmorSlotCount];
    private readonly int[] kills = new int[ArmorSlotCount];
    private readonly int[] requirements = new int[ArmorSlotCount];

    public override void Init()
    {
        base.Init();
        IsDirty = true;
    }

    public override void Update(float _dt)
    {
        base.Update(_dt);
        var player = xui?.playerUI?.entityPlayer;
        int interval = 0;
        int row = 0;
        bool refresh = IsDirty;
        for (var slot = EquipmentSlots.Head; slot <= EquipmentSlots.Feet; slot++)
        {
            var item = ArmorUpgrades.GetEquippedArmor(player, slot);
            if (item == null || AffixUtils.HasFixedAffixes(item))
                continue;

            if (interval == 0)
                interval = WeaponUpgrades.GetKillInterval(player);
            item.TryGetMetadata(WeaponUpgrades.KillsMetadataKey, out float itemKills);
            item.TryGetMetadata(WeaponUpgrades.UpgradesMetadataKey, out float upgrades);
            item.TryGetMetadata(WeaponUpgrades.LastUpgradeMetadataKey, out float lastUpgrade);
            item.TryGetMetadata(WeaponUpgrades.NextUpgradeMetadataKey, out float nextUpgrade);
            int requirement = Mathf.FloorToInt(WeaponUpgrades.GetNextKillRequirement(nextUpgrade, lastUpgrade, upgrades, interval));
            // Populate rows sequentially so missing armor slots never leave gaps in the list.
            refresh |= UpdateRow(row++, slot, Mathf.FloorToInt(itemKills), requirement);
        }
        while (row < ArmorSlotCount)
            refresh |= UpdateRow(row++, EquipmentSlots.None, 0, 0);

        if (refresh)
        {
            IsDirty = false;
            RefreshBindings();
        }
    }

    private bool UpdateRow(int row, EquipmentSlots slot, int currentKills, int requirement)
    {
        if (displayedSlots[row] == slot && kills[row] == currentKills && requirements[row] == requirement)
            return false;

        displayedSlots[row] = slot;
        kills[row] = currentKills;
        requirements[row] = requirement;
        return true;
    }

    public override bool GetBindingValueInternal(ref string value, string bindingName)
    {
        switch (bindingName)
        {
            case "ramarmortitle0": value = GetTitle(0); return true;
            case "ramarmortitle1": value = GetTitle(1); return true;
            case "ramarmortitle2": value = GetTitle(2); return true;
            case "ramarmortitle3": value = GetTitle(3); return true;
            case "ramarmorkills0": value = GetProgress(0); return true;
            case "ramarmorkills1": value = GetProgress(1); return true;
            case "ramarmorkills2": value = GetProgress(2); return true;
            case "ramarmorkills3": value = GetProgress(3); return true;
            default: return base.GetBindingValueInternal(ref value, bindingName);
        }
    }

    private string GetTitle(int row) => requirements[row] > 0
        ? Localization.Get(TitleKeys[(int)displayedSlots[row] - (int)EquipmentSlots.Head])
        : string.Empty;

    private string GetProgress(int row) => requirements[row] > 0 ? $"{kills[row]}/{requirements[row]}" : string.Empty;
}
