using System;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UpgradeShopController : MonoBehaviour
{
    [SerializeField] private ShopPanelUI shopPanel;
    [SerializeField] private TowerController[] towerPrefabs;
    [SerializeField] private string progressKey = GameScenes.ProgressKey;

    public ShopService Shop { get; private set; }
    public bool IsOpen => Shop != null && Shop.IsShopOpen;
    public int Coins => Shop == null ? 0 : Shop.Coins;
    public event Action Changed;
    public event Action<ShopItem> ShopItemPurchased;

    private void Start()
    {
        if (shopPanel == null || towerPrefabs == null || towerPrefabs.Length != 3 ||
            towerPrefabs.Any(tower => tower == null) || string.IsNullOrWhiteSpace(progressKey))
        {
            Debug.LogError("UpgradeShopController necesita tienda, tres prefabs de torres y clave de progreso.", this);
            enabled = false;
            return;
        }
        try
        {
            Shop = new ShopService(ShopCatalog.CrearEjemplo(), new PlayerPrefsProgressStore(progressKey));
        }
        catch (Exception error)
        {
            Debug.LogError($"No se pudo cargar el progreso de la tienda: {error}", this);
            enabled = false;
            return;
        }
        Shop.Changed += NotifyChanged;
        Shop.OpenShop();
        shopPanel.Initialize(this);
    }

    private void OnEnable()
    {
        if (Shop != null)
            Shop.Changed += NotifyChanged;
    }

    private void OnDisable()
    {
        if (Shop != null)
            Shop.Changed -= NotifyChanged;
    }

    public int GetTowerSlots(TowerKind tower) => Shop == null ? 0 : Shop.GetTowerSlots(tower);
    public int GetTowerLevel(TowerKind tower) => Shop == null ? 1 : Shop.GetTowerLevel(tower);

    public Sprite GetTowerPreviewSprite(int towerIndex) =>
        towerIndex >= 0 && towerIndex < towerPrefabs.Length && towerPrefabs[towerIndex] != null
            ? towerPrefabs[towerIndex].GetLevelSprite(GetTowerLevel((TowerKind)towerIndex)) : null;

    public ShopItem[] GetShopItems() => Shop == null ? Array.Empty<ShopItem>() : Shop.GetItemsByPrice();

    public PurchaseResult CanBuyShopItem(int productId)
    {
        if (!IsOpen)
            return PurchaseResult.ShopClosed;
        if (!Array.Exists(GetShopItems(), item => item.Id == productId))
            return PurchaseResult.InvalidProduct;
        return Shop.CanBuy(productId);
    }

    public PurchaseResult BuyShopItem(int productId)
    {
        PurchaseResult result = CanBuyShopItem(productId);
        if (result != PurchaseResult.Success)
            return result;
        result = Shop.Buy(productId);
        if (result == PurchaseResult.Success)
            ShopItemPurchased?.Invoke(Array.Find(GetShopItems(), item => item.Id == productId));
        return result;
    }

    public void ContinueFromShop()
    {
        if (!IsOpen)
            return;
        Shop.CloseShop();
        GameScenes.LeaveShop();
    }

    private void NotifyChanged() => Changed?.Invoke();
}
