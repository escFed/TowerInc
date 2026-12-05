using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class ShopPanelUI : MonoBehaviour
{
    [Serializable]
    private sealed class Node
    {
        public int Id;
        public UnityEngine.UI.Image Background;
        public UnityEngine.UI.Outline Border;
        public UnityEngine.UI.Button Button;
        public TMP_Text Name;
        public TMP_Text Status;
        public GameObject Glow;
        public GameObject Connection;
        [TextArea(2, 5)] public string Description = string.Empty;
        public UnityEngine.UI.Image Icon;
        public UnityEngine.UI.Image Badge;
        public UnityEngine.UI.Image Coin;
        public TMP_Text Price;
        public GameObject Separator;
        public ShopNodeFeedback Feedback;
        [NonSerialized] public UnityAction SelectAction;
    }

    [Serializable]
    private sealed class Copy
    {
        public string ShopTitle = "TOWER UPGRADES";
        public string Back = "CONTINUE  >";
        public string Buy = "BUY UPGRADE";
        public string BuyUnavailable = "UNAVAILABLE";
        public string UpgradeComplete = "UPGRADE COMPLETE";
        public string PurchaseSuccess = "UPGRADE APPLIED";
        public string PurchaseSaveFailed = "Could not save your purchase. Please try again.";
        public string InsufficientCoinsStatus = "Not enough credits.";
        public string TowerLockedStatus = "Unlock this tower first.";
        public string PrerequisiteLockedStatus = "Purchase the required upgrade first.";
        public string UnknownTitle = "UNKNOWN UPGRADE";
        public string UnknownDescription = "Purchase a neighbouring upgrade to reveal this option.";
        public string UnknownRequirement = "This upgrade has not been discovered yet.";
        public string NoRequirement = "No purchase requirement.";
        public string Requires = "Requires: {name}";
        public string UndiscoveredRequirement = "Requires an undiscovered upgrade.";
    }

    [Header("Shared node layout")]
    [SerializeField, Range(110, 280)] private float nodeSize = 174;
    [SerializeField, Min(12)] private float horizontalGap = 28;
    [SerializeField, Min(12)] private float verticalGap = 12;
    [Header("Holographic appearance")]
    [SerializeField] private Color accent = new Color(0, 0.92f, 0.96f, 1);
    [SerializeField] private Color muted = new Color(0.46f, 0.51f, 0.55f, 1);
    [SerializeField] private Sprite lockedIcon;
    [SerializeField] private Copy copy = new Copy();
    [Header("Editable Canvas elements")]
    [SerializeField] private List<Node> productNodes = new List<Node>();
    [SerializeField] private GameObject overlay;
    [SerializeField] private TMP_Text hudCoins;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_Text detailTitle;
    [SerializeField] private TMP_Text continueLabel;
    [SerializeField] private UnityEngine.UI.Button continueButton;
    [SerializeField] private TMP_Text treeLegend;
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipTitle;
    [SerializeField] private TMP_Text tooltipProgress;
    [SerializeField] private TMP_Text tooltipDescription;
    [SerializeField] private TMP_Text tooltipRequirement;
    [SerializeField] private TMP_Text tooltipPrice;
    [SerializeField] private TMP_Text tooltipStatus;
    [SerializeField] private TMP_Text detailCategory;
    [SerializeField] private TMP_Text detailStatLabel;
    [SerializeField] private TMP_Text detailStatValue;
    [SerializeField] private UnityEngine.UI.Image detailPreview;
    [SerializeField] private UnityEngine.UI.Image detailCoin;
    [SerializeField] private UnityEngine.UI.Button buyButton;
    [SerializeField] private TMP_Text buyLabel;
    [SerializeField] private RectTransform board;
    [SerializeField] private RectTransform viewport;

    private readonly Dictionary<int, Node> nodes = new Dictionary<int, Node>();
    private readonly Dictionary<int, int> treeParents = new Dictionary<int, int>();
    private readonly Dictionary<int, ShopItem> products = new Dictionary<int, ShopItem>();
    private HashSet<int> revealed = new HashSet<int>();
    private UpgradeShopController shopController;
    private ShopCatalog previewCatalog;
    private int selectedId = -1;
    private bool geometryDirty = true;
    private bool canvasRedrawPending = true;
    private float messageUntil;
    public float NodeSize => nodeSize;
    public int SelectedProductId => selectedId;
    public bool IsProductRevealed(int id) => revealed.Contains(id);

    public void ResetEnglishCopy() => copy = new Copy();
    public Sprite GetHolographicTowerIcon(TowerKind tower)
    {
        foreach (Node node in productNodes)
            if (products.TryGetValue(node.Id, out ShopItem item) && item.Torre == tower && node.Background.TryGetComponent(out ShopNodeArt art)) return art.TowerIcon;
        return null;
    }

    public bool TryGetProductPresentation(int id, TowerKind tower, out RectTransform anchor, out Color color)
    {
        CacheNodes();
        color = accent;
        anchor = nodes.TryGetValue(id, out Node node) && node.Background != null ? node.Background.rectTransform : null;
        return anchor != null && anchor.gameObject.activeInHierarchy;
    }

    public void CopyVisibleProductAnchors(List<RectTransform> anchors)
    {
        CacheNodes();
        anchors.Clear();
        foreach (Node node in nodes.Values)
            if (node.Background != null && node.Background.gameObject.activeInHierarchy)
                anchors.Add(node.Background.rectTransform);
    }

    public void Initialize(UpgradeShopController manager)
    {
        if (manager == null || overlay == null || board == null || buyButton == null || continueButton == null)
        {
            Debug.LogError("ShopPanelUI requires its Canvas, graph and purchase controls.", this);
            return;
        }
        if (shopController != null) shopController.Changed -= Refresh;
        shopController = manager;
        shopController.Changed += Refresh;
        CacheNodes();
        foreach (Node node in nodes.Values)
        {
            if (node.SelectAction != null) node.Button.onClick.RemoveListener(node.SelectAction);
            int id = node.Id;
            node.SelectAction = () => SelectProduct(id);
            node.Button.onClick.AddListener(node.SelectAction);
            if (node.Feedback != null) node.Feedback.Bind(() => SelectProduct(id));
        }
        buyButton.onClick.RemoveListener(BuySelected);
        buyButton.onClick.AddListener(BuySelected);
        continueButton.onClick.RemoveListener(manager.ContinueFromShop);
        continueButton.onClick.AddListener(manager.ContinueFromShop);
        ApplyGlobalNodeSize();
        RefreshTreeConnections();
        canvasRedrawPending = true;
        Refresh();
    }

    private void OnEnable() { geometryDirty = true; canvasRedrawPending = true; }
    private void OnValidate() => geometryDirty = true;
    private void OnRectTransformDimensionsChange() => geometryDirty = true;

    private void LateUpdate()
    {
        if (geometryDirty && gameObject.scene.IsValid())
        {
            ApplyGlobalNodeSize();
            RefreshTreeConnections();
            geometryDirty = false;
        }
        if (canvasRedrawPending && overlay != null && overlay.activeInHierarchy)
        {
            // Rebuild static batches once after initialization/reactivation, including editor reloads.
            foreach (UnityEngine.UI.Graphic graphic in overlay.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                graphic.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            canvasRedrawPending = false;
        }
        if (Application.isPlaying && messageUntil > 0 && Time.unscaledTime >= messageUntil)
        {
            messageUntil = 0;
            if (tooltipStatus != null) tooltipStatus.text = string.Empty;
        }
    }

    private void OnDestroy()
    {
        if (shopController != null) shopController.Changed -= Refresh;
    }

    private void CacheNodes()
    {

        nodes.Clear();
        foreach (Node node in productNodes)
            if (node != null && node.Background != null) nodes[node.Id] = node;
    }

    private NodoABB Root => shopController != null && shopController.Shop != null
        ? shopController.Shop.ProductTreeRoot : (previewCatalog ?? (previewCatalog = ShopCatalog.CrearEjemplo())).Raiz;

    private void CacheProducts()
    {
        products.Clear();
        ShopItem[] items = shopController != null && shopController.Shop != null
            ? shopController.GetShopItems() : (previewCatalog ?? (previewCatalog = ShopCatalog.CrearEjemplo())).ObtenerPorId();
        foreach (ShopItem item in items) products[item.Id] = item;
        revealed = ShopDiscovery.GetRevealedIds(Root, items);
    }

    public void Refresh()
    {
        CacheNodes();
        CacheProducts();
        if (overlay == null) return;
        bool open = shopController == null || shopController.IsOpen;
        bool wasActive = overlay.activeInHierarchy;
        overlay.SetActive(open);
        if (open && !wasActive) canvasRedrawPending = true;
        if (!open) return;
        if (title != null) title.text = copy.ShopTitle;
        if (continueLabel != null) continueLabel.text = copy.Back;
        if (balance != null) balance.text = shopController == null ? "0" : shopController.Coins.ToString();
        if (hudCoins != null && hudCoins != balance) hudCoins.text = balance.text;
        if (selectedId < 0 || !products.ContainsKey(selectedId))
            foreach (ShopItem item in products.Values)
                if (revealed.Contains(item.Id)) { selectedId = item.Id; break; }
        foreach (Node node in nodes.Values)
            if (products.TryGetValue(node.Id, out ShopItem item)) RefreshNode(node, item);
        RefreshDetails();
    }

    private void RefreshNode(Node node, ShopItem item)
    {
        bool known = revealed.Contains(item.Id);
        node.Background.gameObject.SetActive(true);
        node.Name.gameObject.SetActive(false);
        node.Status.gameObject.SetActive(known);
        node.Icon.sprite = known ? node.Icon.sprite : lockedIcon;
        // The assigned product sprite is preserved separately from the temporary mystery presentation.
        if (known && node.Background.TryGetComponent(out ShopNodeArt art)) node.Icon.sprite = art.TowerIcon;
        node.Icon.color = known ? accent : muted;
        node.Status.text = known ? item.NivelActual + " / " + item.NivelMaximo : string.Empty;
        if (node.Badge != null) node.Badge.gameObject.SetActive(known);
        if (node.Coin != null) node.Coin.gameObject.SetActive(known && item.PuedeMejorarse);
        if (node.Price != null)
        {
            node.Price.gameObject.SetActive(known);
            node.Price.text = known && item.PuedeMejorarse ? item.PrecioActual.ToString() : known ? "MAX" : string.Empty;
        }
        if (node.Separator != null) node.Separator.SetActive(known);
        if (node.Feedback != null) node.Feedback.SetPresentation(known, node.Id == selectedId, accent);
        bool bright = known && treeParents.TryGetValue(node.Id, out int parentId) && revealed.Contains(parentId);
        SetLine(node.Connection, bright ? WithAlpha(accent, 0.75f) : WithAlpha(muted, 0.47f));
        SetLine(node.Glow, bright ? WithAlpha(accent, 0.08f) : Color.clear);
    }

    public void SelectProduct(int id)
    {
        if (!nodes.ContainsKey(id) || !products.ContainsKey(id)) return;
        selectedId = id;
        messageUntil = 0;
        if (tooltipStatus != null) tooltipStatus.text = string.Empty;
        Refresh();
    }

    public void BuySelected()
    {
        if (shopController == null || !revealed.Contains(selectedId)) return;
        PurchaseResult result = shopController.BuyShopItem(selectedId);
        Refresh();
        if (result == PurchaseResult.Success && nodes.TryGetValue(selectedId, out Node node)) node.Feedback?.Pulse();
        tooltipStatus.text = result == PurchaseResult.Success ? copy.PurchaseSuccess :
            result == PurchaseResult.SaveFailed ? copy.PurchaseSaveFailed : StatusText(result);
        tooltipStatus.color = result == PurchaseResult.Success ? accent : new Color(1, 0.72f, 0.3f);
        messageUntil = Time.unscaledTime + 2.4f;
    }

    private void RefreshDetails()
    {
        if (tooltip == null || !products.TryGetValue(selectedId, out ShopItem item)) return;
        tooltip.gameObject.SetActive(true);
        bool known = revealed.Contains(selectedId);
        bool hasShop = shopController != null && shopController.Shop != null;
        PurchaseResult result = hasShop ? shopController.CanBuyShopItem(selectedId) : PurchaseResult.InsufficientCoins;
        Node node = nodes[selectedId];
        tooltipTitle.text = known ? node.Name.text.ToUpperInvariant() : copy.UnknownTitle;
        tooltipDescription.text = known ? node.Description : copy.UnknownDescription;
        detailCategory.text = known ? TowerName(item.Torre).ToUpperInvariant() + " SYSTEMS" : "CLASSIFIED";
        detailPreview.sprite = known && node.Background.TryGetComponent(out ShopNodeArt art) ? art.TowerIcon : lockedIcon;
        detailPreview.color = known ? accent : muted;
        tooltipProgress.text = known ? item.NivelActual + " / " + item.NivelMaximo : "—";
        tooltipPrice.text = known && item.PuedeMejorarse ? item.PrecioActual.ToString() : "—";
        detailCoin.gameObject.SetActive(known && item.PuedeMejorarse);
        tooltipRequirement.text = !known ? copy.UnknownRequirement : Requirement(item);
        detailStatLabel.text = known ? StatLabel(item.Efecto) : "DISCOVERY";
        detailStatValue.text = known ? StatValue(item) : "UNREVEALED";
        buyButton.interactable = known && hasShop && result == PurchaseResult.Success;
        buyLabel.text = !known ? copy.BuyUnavailable : !item.PuedeMejorarse ? copy.UpgradeComplete : copy.Buy;
        if (messageUntil <= 0)
        {
            tooltipStatus.text = known && result != PurchaseResult.Success && result != PurchaseResult.MaxLevel ? StatusText(result) : string.Empty;
            tooltipStatus.color = muted;
        }
    }

    private string Requirement(ShopItem item)
    {
        if (item.PrerequisiteId < 0) return copy.NoRequirement;
        if (!revealed.Contains(item.PrerequisiteId)) return copy.UndiscoveredRequirement;
        return products.TryGetValue(item.PrerequisiteId, out ShopItem prerequisite)
            ? copy.Requires.Replace("{name}", nodes.TryGetValue(prerequisite.Id, out Node node) ? node.Name.text : prerequisite.Nombre)
            : copy.UndiscoveredRequirement;
    }

    private string StatValue(ShopItem item)
    {
        int current = item.NivelActual;
        int next = item.PuedeMejorarse ? current + 1 : current;
        if (item.Efecto == ShopEffectType.TowerSlot)
        {
            int slots = shopController == null ? 1 + current : shopController.GetTowerSlots(item.Torre);
            return slots + (item.PuedeMejorarse ? " → " + (slots + 1) : string.Empty);
        }
        if (item.Efecto == ShopEffectType.TowerLevel)
        {
            int level = shopController == null ? 1 + current : shopController.GetTowerLevel(item.Torre);
            return level + (item.PuedeMejorarse ? " → " + (level + 1) : string.Empty);
        }
        if (item.Efecto == ShopEffectType.UnlockTower) return current > 0 ? "UNLOCKED" : "LOCKED → UNLOCKED";
        int percent = item.Efecto == ShopEffectType.Range ? 8 : item.Efecto == ShopEffectType.BlastRadius ? 15 : 10;
        return "+" + (current * percent) + "%" + (item.PuedeMejorarse ? " → +" + (next * percent) + "%" : string.Empty);
    }

    private static string StatLabel(ShopEffectType effect) => effect == ShopEffectType.TowerSlot ? "CAPACITY" :
        effect == ShopEffectType.TowerLevel ? "TOWER LEVEL" : effect == ShopEffectType.UnlockTower ? "ACCESS" :
        effect == ShopEffectType.Range ? "RANGE BONUS" : effect == ShopEffectType.AttackSpeed ? "FIRE RATE BONUS" :
        effect == ShopEffectType.BlastRadius ? "BLAST RADIUS BONUS" : "DAMAGE BONUS";

    private string StatusText(PurchaseResult result) => result == PurchaseResult.InsufficientCoins ? copy.InsufficientCoinsStatus :
        result == PurchaseResult.TowerLocked ? copy.TowerLockedStatus : result == PurchaseResult.PrerequisiteLocked ? copy.PrerequisiteLockedStatus :
        result == PurchaseResult.SaveFailed ? copy.PurchaseSaveFailed : result == PurchaseResult.MaxLevel ? copy.UpgradeComplete : copy.BuyUnavailable;

    public static string TowerName(TowerKind tower) => tower == TowerKind.MG ? "Machine Gun" : tower == TowerKind.Missile ? "Missile" : "Cannon";

    public void SetNodeSize(float value)
    {
        nodeSize = Mathf.Clamp(value, 110, 280);
        ArrangeTree();
    }

    public void ApplyGlobalNodeSize()
    {
        CacheNodes();
        float size = Mathf.Clamp(nodeSize, 110, 280);
        foreach (Node node in nodes.Values)
        {
            RectTransform rect = node.Background.rectTransform;
            rect.sizeDelta = Vector2.one * size;
            rect.localScale = Vector3.one;
            // Relative anchors keep internal icon and price positions editable and proportional.
        }
    }

    public void PrepareCanvasForEditing()
    {
        if (Application.isPlaying) return;
        ArrangeTree();
        Refresh();
    }

    public void ArrangeTree()
    {
        CacheNodes();
        if (board == null) return;
        ApplyGlobalNodeSize();
        var ordered = new List<NodoABB>();
        CollectInOrder(Root, ordered);
        float step = (nodeSize + horizontalGap) * 0.5f;
        float width = Mathf.Max(viewport == null ? 1300 : viewport.rect.width, nodeSize + 32 + Mathf.Max(0, ordered.Count - 1) * step);
        float height = Mathf.Max(viewport == null ? 780 : viewport.rect.height, nodeSize + 32 + Mathf.Max(0, Height(Root) - 1) * (nodeSize + verticalGap));
        board.sizeDelta = new Vector2(width, height);
        float left = (width - Mathf.Max(0, ordered.Count - 1) * step) * 0.5f;
        for (int index = 0; index < ordered.Count; index++)
            if (nodes.TryGetValue(ordered[index].info, out Node node))
            {
                RectTransform rect = node.Background.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = Vector2.one * 0.5f;
                rect.anchoredPosition = new Vector2(left + index * step, -16 - nodeSize * 0.5f - Depth(Root, node.Id, 0) * (nodeSize + verticalGap));
            }
        RefreshTreeConnections();
    }

    public void RefreshTreeConnections()
    {
        CacheNodes();
        if (board == null) return;
        treeParents.Clear();
        CollectParents(Root, -1);
        foreach (Node node in nodes.Values)
        {
            bool edge = treeParents.TryGetValue(node.Id, out int parentId) && nodes.TryGetValue(parentId, out _);
            if (node.Connection != null) node.Connection.SetActive(edge);
            if (node.Glow != null) node.Glow.SetActive(edge);
            if (!edge) continue;
            Node parent = nodes[parentId];
            Vector2 from = board.InverseTransformPoint(parent.Background.rectTransform.position);
            Vector2 to = board.InverseTransformPoint(node.Background.rectTransform.position);
            Vector2 direction = (to - from).normalized;
            if (direction.sqrMagnitude < 0.01f) continue;
            float inset = OctagonInset(direction, nodeSize * 0.5f);
            Vector2 start = from + direction * inset;
            Vector2 end = to - direction * inset;
            Vector2 point = (start + end) * 0.5f - new Vector2(board.rect.xMin, board.rect.yMax);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            PositionLine(node.Connection, point, Vector2.Distance(start, end), angle, 2);
            PositionLine(node.Glow, point, Vector2.Distance(start, end), angle, 7);
        }
        geometryDirty = false;
    }

    public static float OctagonInset(Vector2 direction, float halfSize)
    {
        float x = Mathf.Abs(direction.x);
        float y = Mathf.Abs(direction.y);
        return Mathf.Min(halfSize / Mathf.Max(x, 0.0001f), halfSize / Mathf.Max(y, 0.0001f),
            Mathf.Sqrt(2) * halfSize / Mathf.Max(x + y, 0.0001f));
    }

    private static void PositionLine(GameObject line, Vector2 point, float length, float angle, float thickness)
    {
        if (line == null) return;
        RectTransform rect = (RectTransform)line.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = point;
        rect.sizeDelta = new Vector2(length, thickness);
        rect.localRotation = Quaternion.Euler(0, 0, angle);
    }

    private static void SetLine(GameObject line, Color color)
    {
        if (line != null && line.TryGetComponent(out UnityEngine.UI.Image image)) image.color = color;
    }
    private void CollectParents(NodoABB node, int parent)
    {
        if (node == null) return;
        if (parent >= 0) treeParents[node.info] = parent;
        CollectParents(node.hijoIzq, node.info);
        CollectParents(node.hijoDer, node.info);
    }
    private static void CollectInOrder(NodoABB node, List<NodoABB> ordered)
    {
        if (node == null) return;
        CollectInOrder(node.hijoIzq, ordered); ordered.Add(node); CollectInOrder(node.hijoDer, ordered);
    }
    private static int Height(NodoABB node) => node == null ? 0 : 1 + Mathf.Max(Height(node.hijoIzq), Height(node.hijoDer));
    private static int Depth(NodoABB node, int id, int depth) => node == null ? 0 : node.info == id ? depth :
        Depth(id < node.info ? node.hijoIzq : node.hijoDer, id, depth + 1);
    private static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }
}


