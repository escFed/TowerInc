using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TowerUpgradeFeedback : MonoBehaviour
{
    [SerializeField] private UpgradeShopController shopController;
    [SerializeField] private ShopPanelUI shopPanel;
    [SerializeField] private RectTransform shopOverlay;
    [SerializeField] private TowerUpgradeVisual visualPrefab;

    private TowerUpgradeVisual visual;
    private readonly List<RectTransform> visibleCards = new List<RectTransform>(12);

    private void Awake()
    {
        if (shopController == null || shopPanel == null || shopOverlay == null || visualPrefab == null)
        {
            Debug.LogError("TowerUpgradeFeedback necesita UpgradeShopController, tienda, overlay y prefab visual.", this);
            enabled = false;
            return;
        }
        visual = Instantiate(visualPrefab, shopOverlay);
    }

    private void OnEnable()
    {
        if (shopController == null || visual == null)
            return;
        shopController.ShopItemPurchased += HandlePurchased;
        shopController.Changed += HandleChanged;
    }

    private void OnDisable()
    {
        if (shopController != null)
        {
            shopController.ShopItemPurchased -= HandlePurchased;
            shopController.Changed -= HandleChanged;
        }
        if (visual != null)
            visual.Hide();
    }

    private void OnDestroy()
    {
        if (visual != null)
            Destroy(visual.gameObject);
    }

    private void HandleChanged()
    {
        if (!shopController.IsOpen && visual != null)
            visual.Hide();
    }

    private void HandlePurchased(ShopItem item)
    {
        if (!shopController.IsOpen ||
            !shopPanel.TryGetProductPresentation(item.Id, item.Torre, out RectTransform anchor, out Color accent))
            return;
        bool evolution = item.Efecto == ShopEffectType.TowerLevel;
        string headline = evolution ? "LEVEL " + shopController.GetTowerLevel(item.Torre) :
            item.Efecto == ShopEffectType.UnlockTower ? "TOWER UNLOCKED" :
            item.Efecto == ShopEffectType.TowerSlot ? "CAPACITY +1" : "UPGRADE APPLIED";
        shopPanel.CopyVisibleProductAnchors(visibleCards);
        visual.Play(anchor, visibleCards, accent, shopPanel.GetHolographicTowerIcon(item.Torre),
            headline, item.Nombre, evolution);
    }
}

