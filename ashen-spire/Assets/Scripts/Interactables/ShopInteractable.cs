using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ShopInteractable : MonoBehaviour, IPlayerInteractable
{
    [Header("Shop")]
    public string shopName = "Shop";
    public string interactionVerb = "Trade";
    public ShopListing[] sellToPlayer;
    public ShopBuybackListing[] buyFromPlayer;

    [Header("UI")]
    public Vector2 panelSize = new Vector2(700f, 460f);
    public float uiScale = 2f;
    public KeyCode closeKey = KeyCode.Escape;
    public bool useBag3GridArtwork = true;
    public Texture2D bag3GridArtwork;
    public int gridColumns = 3;
    public Color gridFallbackTint = new Color(0.025f, 0.02f, 0.04f, 0.94f);
    public Color slotTint = new Color(0.08f, 0.065f, 0.12f, 0.68f);
    public Color slotHoverTint = new Color(0.5f, 0.18f, 0.78f, 0.46f);
    public Color textColor = new Color(0.88f, 0.84f, 0.96f, 1f);

    [Header("World Label")]
    public bool showWorldLabel = true;
    public Vector3 labelWorldOffset = new Vector3(0f, 1.35f, 0f);
    public float worldLabelUiScale = 1.6f;
    public Color worldLabelColor = Color.white;

    private static ShopInteractable openShop;

    private PlayerInventory currentInventory;
    private PlayerProgression currentProgression;
    private Vector2 buyScroll;
    private Vector2 sellScroll;
    private string feedbackMessage = string.Empty;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle smallStyle;
    private GUIStyle quantityStyle;
    private GUIStyle buttonStyle;
    private GUIStyle worldLabelStyle;
    private float activeUiScale = 1f;
    private float styleUiScale = -1f;
    private float worldLabelStyleUiScale = -1f;

    public string InteractionPrompt => $"{interactionVerb} with {shopName}";

    private bool IsOpen => openShop == this;

    private void Reset()
    {
        Collider2D shopCollider = GetComponent<Collider2D>();
        shopCollider.isTrigger = true;
        ResolveBag3Artwork();
    }

    private void Awake()
    {
        ResolveBag3Artwork();
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(closeKey))
        {
            UiInputBlocker.ConsumeEscapeThisFrame();
            CloseShop();
        }
    }

    private void OnGUI()
    {
        DrawWorldLabel();

        if (!IsOpen || currentInventory == null)
        {
            return;
        }

        activeUiScale = GetEffectiveUiScale();
        Vector2 scaledPanelSize = panelSize * activeUiScale;
        Rect panel = new Rect(
            (Screen.width - scaledPanelSize.x) * 0.5f,
            (Screen.height - scaledPanelSize.y) * 0.5f,
            scaledPanelSize.x,
            scaledPanelSize.y);

        EnsureStyles();
        DrawBag3Panel(panel);
        GUI.Label(new Rect(panel.x + S(24f), panel.y + S(16f), panel.width - S(48f), S(32f)), $"{shopName} - Ash: {GetPlayerAsh()}", titleStyle);
        GUI.Label(new Rect(panel.x + S(24f), panel.y + S(50f), panel.width - S(48f), S(24f)), feedbackMessage, smallStyle);

        Rect buyRect = new Rect(panel.x + S(24f), panel.y + S(84f), (panel.width - S(72f)) * 0.5f, panel.height - S(148f));
        Rect sellRect = new Rect(buyRect.xMax + S(24f), buyRect.y, buyRect.width, buyRect.height);
        DrawBuyList(buyRect);
        DrawSellList(sellRect);

        if (GUI.Button(new Rect(panel.xMax - S(130f), panel.yMax - S(48f), S(104f), S(32f)), "Close", buttonStyle))
        {
            CloseShop();
        }
    }

    private void DrawWorldLabel()
    {
        if (!showWorldLabel || string.IsNullOrWhiteSpace(shopName) || Camera.main == null || HasStoryNpcLabel())
        {
            return;
        }

        Vector3 screenWorldPosition = transform.position + labelWorldOffset;
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(screenWorldPosition);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        float scale = GetEffectiveWorldLabelScale();
        EnsureWorldLabelStyle(scale);
        Rect nameRect = new Rect(
            screenPosition.x - 110f * scale,
            Screen.height - screenPosition.y - 42f * scale,
            220f * scale,
            30f * scale);
        GUI.Label(nameRect, shopName, worldLabelStyle);
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        return inventory != null && (HasAnySellListing() || HasAnyBuybackListing());
    }

    public void Interact(PlayerInventory inventory)
    {
        if (inventory == null)
        {
            return;
        }

        if (openShop != null && openShop != this)
        {
            openShop.CloseShop();
        }

        currentInventory = inventory;
        currentProgression = inventory.GetComponent<PlayerProgression>();
        if (currentProgression == null)
        {
            currentProgression = PlayerProgression.GetOrAdd(inventory.gameObject);
        }

        feedbackMessage = string.Empty;
        openShop = this;
    }

    private void OnValidate()
    {
        if (sellToPlayer != null)
        {
            foreach (ShopListing listing in sellToPlayer)
            {
                listing?.OnValidate();
            }
        }

        if (buyFromPlayer != null)
        {
            foreach (ShopBuybackListing listing in buyFromPlayer)
            {
                listing?.OnValidate();
            }
        }
    }

    private void DrawBuyList(Rect rect)
    {
        GUI.Label(new Rect(rect.x, rect.y - S(28f), rect.width, S(24f)), "Buy", labelStyle);
        if (sellToPlayer == null || sellToPlayer.Length == 0)
        {
            GUI.Label(new Rect(rect.x + S(12f), rect.y + S(12f), rect.width - S(24f), S(26f)), "No goods.", smallStyle);
            return;
        }

        int columns = Mathf.Max(1, gridColumns);
        float padding = S(8f);
        float cellSize = (rect.width - padding * (columns + 1)) / columns;
        float cellHeight = cellSize + S(78f);
        int rows = Mathf.CeilToInt(sellToPlayer.Length / (float)columns);
        Rect content = new Rect(0f, 0f, rect.width - S(20f), Mathf.Max(rect.height, rows * (cellHeight + padding) + padding));
        buyScroll = GUI.BeginScrollView(rect, buyScroll, content, false, true);

        for (int index = 0; index < sellToPlayer.Length; index++)
        {
            ShopListing listing = sellToPlayer[index];
            if (listing == null || listing.item == null)
            {
                continue;
            }

            int rowIndex = index / columns;
            int columnIndex = index % columns;
            Rect cell = new Rect(
                padding + columnIndex * (cellSize + padding),
                padding + rowIndex * (cellHeight + padding),
                cellSize,
                cellHeight);

            DrawShopCellBackground(cell);
            DrawItemIcon(listing.item, InnerRect(new Rect(cell.x, cell.y + S(8f), cell.width, cellSize * 0.62f), S(8f)));
            GUI.Label(new Rect(cell.x + S(8f), cell.y + cellSize * 0.62f + S(12f), cell.width - S(16f), S(26f)), listing.item.displayName, smallStyle);
            GUI.Label(new Rect(cell.x + S(8f), cell.y + cellSize * 0.62f + S(40f), cell.width - S(16f), S(22f)), $"x{listing.quantity} / {listing.ashPrice} Ash", quantityStyle);
            GUI.enabled = listing.IsAvailable && GetPlayerAsh() >= listing.ashPrice;
            if (GUI.Button(new Rect(cell.x + S(10f), cell.yMax - S(36f), cell.width - S(20f), S(28f)), "Buy", buttonStyle))
            {
                TryBuy(listing);
            }
            GUI.enabled = true;
        }

        GUI.EndScrollView();
    }

    private void DrawSellList(Rect rect)
    {
        GUI.Label(new Rect(rect.x, rect.y - S(28f), rect.width, S(24f)), "Sell", labelStyle);
        if (buyFromPlayer == null || buyFromPlayer.Length == 0)
        {
            GUI.Label(new Rect(rect.x + S(12f), rect.y + S(12f), rect.width - S(24f), S(26f)), "This shop is not buying items.", smallStyle);
            return;
        }

        int columns = Mathf.Max(1, gridColumns);
        float padding = S(8f);
        float cellSize = (rect.width - padding * (columns + 1)) / columns;
        float cellHeight = cellSize + S(78f);
        int rows = Mathf.CeilToInt(buyFromPlayer.Length / (float)columns);
        Rect content = new Rect(0f, 0f, rect.width - S(20f), Mathf.Max(rect.height, rows * (cellHeight + padding) + padding));
        sellScroll = GUI.BeginScrollView(rect, sellScroll, content, false, true);

        for (int index = 0; index < buyFromPlayer.Length; index++)
        {
            ShopBuybackListing listing = buyFromPlayer[index];
            if (listing == null || listing.item == null)
            {
                continue;
            }

            int owned = currentInventory.GetItemCount(listing.item.itemId);
            int rowIndex = index / columns;
            int columnIndex = index % columns;
            Rect cell = new Rect(
                padding + columnIndex * (cellSize + padding),
                padding + rowIndex * (cellHeight + padding),
                cellSize,
                cellHeight);

            DrawShopCellBackground(cell);
            DrawItemIcon(listing.item, InnerRect(new Rect(cell.x, cell.y + S(8f), cell.width, cellSize * 0.62f), S(8f)));
            GUI.Label(new Rect(cell.x + S(8f), cell.y + cellSize * 0.62f + S(12f), cell.width - S(16f), S(26f)), listing.item.displayName, smallStyle);
            GUI.Label(new Rect(cell.x + S(8f), cell.y + cellSize * 0.62f + S(40f), cell.width - S(16f), S(22f)), $"Own {owned} / +{listing.ashReward}", quantityStyle);
            GUI.enabled = listing.IsAvailable && owned >= listing.quantity;
            if (GUI.Button(new Rect(cell.x + S(10f), cell.yMax - S(36f), cell.width - S(20f), S(28f)), "Sell", buttonStyle))
            {
                TrySell(listing);
            }
            GUI.enabled = true;
        }

        GUI.EndScrollView();
    }

    private void TryBuy(ShopListing listing)
    {
        if (listing == null || !listing.IsAvailable)
        {
            return;
        }

        if (currentProgression == null || !currentProgression.TrySpendAshEssence(listing.ashPrice))
        {
            feedbackMessage = "Not enough ash.";
            return;
        }

        if (!currentInventory.AddItem(listing.item, listing.quantity))
        {
            currentProgression.AddAshEssence(listing.ashPrice);
            feedbackMessage = "Could not add item.";
            return;
        }

        if (!listing.unlimitedStock)
        {
            listing.stock = Mathf.Max(0, listing.stock - 1);
        }

        feedbackMessage = $"Bought {listing.item.displayName}.";
    }

    private void TrySell(ShopBuybackListing listing)
    {
        if (listing == null || !listing.IsAvailable)
        {
            return;
        }

        if (!currentInventory.RemoveItem(listing.item.itemId, listing.quantity))
        {
            feedbackMessage = "You do not have enough items.";
            return;
        }

        if (currentProgression == null)
        {
            currentProgression = PlayerProgression.GetOrAdd(currentInventory.gameObject);
        }

        currentProgression?.AddAshEssence(listing.ashReward);
        feedbackMessage = $"Sold {listing.item.displayName}.";
    }

    private void DrawItemIcon(ItemDefinition item, Rect rect)
    {
        if (item != null && item.icon != null)
        {
            SpriteGuiUtility.DrawSprite(rect, item.icon);
        }
    }

    private void DrawBag3Panel(Rect rect)
    {
        if (useBag3GridArtwork && bag3GridArtwork != null)
        {
            GUI.DrawTexture(rect, bag3GridArtwork, ScaleMode.StretchToFill, true);
            return;
        }

        DrawTintRect(rect, gridFallbackTint);
        DrawTintRect(InnerRect(rect, S(16f)), new Color(0.11f, 0.08f, 0.15f, 0.36f));
    }

    private void DrawShopCellBackground(Rect rect)
    {
        bool isHovered = rect.Contains(Event.current.mousePosition);
        DrawTintRect(rect, isHovered ? slotHoverTint : slotTint);
    }

    private static Rect InnerRect(Rect rect, float padding)
    {
        return new Rect(
            rect.x + padding,
            rect.y + padding,
            Mathf.Max(0f, rect.width - padding * 2f),
            Mathf.Max(0f, rect.height - padding * 2f));
    }

    private static void DrawTintRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null && Mathf.Approximately(styleUiScale, activeUiScale))
        {
            return;
        }

        styleUiScale = activeUiScale;
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(18 * activeUiScale),
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(15 * activeUiScale),
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        smallStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(11 * activeUiScale),
            wordWrap = true,
            normal = { textColor = textColor }
        };

        quantityStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(11 * activeUiScale),
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.RoundToInt(12 * activeUiScale),
            fontStyle = FontStyle.Bold
        };
    }

    private float GetEffectiveUiScale()
    {
        float desiredScale = Mathf.Max(1f, uiScale);
        float maxWidthScale = (Screen.width - 48f) / Mathf.Max(1f, panelSize.x);
        float maxHeightScale = (Screen.height - 48f) / Mathf.Max(1f, panelSize.y);
        return Mathf.Max(1f, Mathf.Min(desiredScale, maxWidthScale, maxHeightScale));
    }

    private float GetEffectiveWorldLabelScale()
    {
        return Mathf.Clamp(worldLabelUiScale, 1f, 2.5f);
    }

    private void EnsureWorldLabelStyle(float scale)
    {
        if (worldLabelStyle != null && Mathf.Approximately(worldLabelStyleUiScale, scale))
        {
            return;
        }

        worldLabelStyleUiScale = scale;
        worldLabelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(14 * scale),
            normal = { textColor = worldLabelColor }
        };
    }

    private bool HasStoryNpcLabel()
    {
        StoryNpc storyNpc = GetComponent<StoryNpc>();
        return storyNpc != null && storyNpc.enabled;
    }

    private float S(float value)
    {
        return value * activeUiScale;
    }

    private void ResolveBag3Artwork()
    {
        if (bag3GridArtwork != null)
        {
            return;
        }

#if UNITY_EDITOR
        bag3GridArtwork = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Generated/bag3.png");
#endif
    }

    private int GetPlayerAsh()
    {
        return currentProgression != null ? currentProgression.AshEssence : 0;
    }

    private bool HasAnySellListing()
    {
        if (sellToPlayer == null)
        {
            return false;
        }

        foreach (ShopListing listing in sellToPlayer)
        {
            if (listing != null && listing.item != null)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasAnyBuybackListing()
    {
        if (buyFromPlayer == null)
        {
            return false;
        }

        foreach (ShopBuybackListing listing in buyFromPlayer)
        {
            if (listing != null && listing.item != null)
            {
                return true;
            }
        }

        return false;
    }

    private void CloseShop()
    {
        if (openShop == this)
        {
            openShop = null;
        }

        currentInventory = null;
        currentProgression = null;
    }

    private void OnDisable()
    {
        CloseShop();
    }
}
