using UnityEngine;
using UnityEngine.Scripting;
using WeaponAffixesProject;

[Preserve]
public class XUiC_ActiveItemKillsUpgrades : XUiController
{
    private const int HudBaseY = 55;
    private EntityPlayerLocal localPlayer;

    private float kills;
    private float nextUpgrade;
    private bool hasKills;
    private bool hasNextUpgrade;
    private bool ammoHudVisible;
    private bool killcounterVisible = true;
    private int baseY;
    private bool baseYCaptured;

    public override void Init()
    {
        base.Init();
        IsDirty = true;
    }

    public override void Update(float _dt)
    {
        base.Update(_dt);

        if (localPlayer == null && XUi.IsGameRunning())
            localPlayer = xui.playerUI.entityPlayer;
        if (localPlayer == null || viewComponent == null)
            return;

        if (!baseYCaptured)
        {
            baseY = viewComponent.Position.y;
            baseYCaptured = true;
        }

        ItemValue heldItem = localPlayer.inventory.holdingItemItemValue;

        float newKills = 0f, newNextUpgrade = 0f;
        bool newHasKills = false, newHasNextUpgrade = false;
        bool newAmmoHudVisible = false;
        bool newKillcounterVisible = WeaponUpgrades.IsKillcounterVisible();

        if (heldItem != null && !heldItem.IsEmpty())
        {
            newHasKills = heldItem.TryGetMetadata(WeaponUpgrades.KillsMetadataKey, out newKills);
            newHasNextUpgrade = heldItem.TryGetMetadata(WeaponUpgrades.NextUpgradeMetadataKey, out newNextUpgrade);

            // The stats panel never follows the ammo HUD.
            newAmmoHudVisible = baseY == HudBaseY &&
                EffectManager.GetValue(PassiveEffects.MagazineSize, heldItem, 0f, localPlayer) > 0f;
        }

        bool needsRefresh = IsDirty || newKills != kills || newNextUpgrade != nextUpgrade ||
            newHasKills != hasKills || newHasNextUpgrade != hasNextUpgrade ||
            newAmmoHudVisible != ammoHudVisible || newKillcounterVisible != killcounterVisible;

        if (needsRefresh)
        {
            kills = newKills;
            nextUpgrade = newNextUpgrade;
            hasKills = newHasKills;
            hasNextUpgrade = newHasNextUpgrade;
            ammoHudVisible = newAmmoHudVisible;
            killcounterVisible = newKillcounterVisible;

            UpdatePanelPosition();

            IsDirty = false;
            RefreshBindings();
        }
    }

    private void UpdatePanelPosition()
    {
        if (viewComponent == null) return;

        // Only the HUD instance follows the ammo display. The character stats
        // instance must remain aligned with the vanilla stat rows.
        if (baseY != HudBaseY) return;

        int y = baseY;
        if (ammoHudVisible) y += 46;

        viewComponent.Position = new Vector2i(viewComponent.Position.x, y);
    }

    public override bool GetBindingValueInternal(ref string _value, string _bindingName)
    {
        switch (_bindingName)
        {
            case "kills":
                _value = hasKills ? Mathf.FloorToInt(kills).ToString() : "0";
                return true;

            case "nextUpgrade":
                _value = hasNextUpgrade ? Mathf.FloorToInt(nextUpgrade).ToString() : "0";
                return true;

            case "kuvisible":
                _value = (killcounterVisible && (hasKills || hasNextUpgrade)).ToString().ToLowerInvariant();
                return true;

            case "kustatsvisible":
                _value = (hasKills || hasNextUpgrade).ToString().ToLowerInvariant();
                return true;
        }

        return base.GetBindingValueInternal(ref _value, _bindingName);
    }
}
