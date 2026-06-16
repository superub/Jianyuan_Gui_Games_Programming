using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CraftingMenuInteractable : MonoBehaviour, IPlayerInteractable
{
    [Header("Crafting")]
    public string stationName = "Crafting Station";
    public string interactionVerb = "Craft";
    public CraftingRecipe[] recipes;

    [Header("UI")]
    public Vector2 panelSize = new Vector2(680f, 440f);
    public float uiScale = 2f;
    public KeyCode closeKey = KeyCode.Escape;
    public bool useBag3GridArtwork = true;
    public Texture2D bag3GridArtwork;
    public int gridColumns = 3;
    public Color gridFallbackTint = new Color(0.025f, 0.02f, 0.04f, 0.94f);
    public Color slotTint = new Color(0.08f, 0.065f, 0.12f, 0.68f);
    public Color slotHoverTint = new Color(0.5f, 0.18f, 0.78f, 0.46f);
    public Color textColor = new Color(0.88f, 0.84f, 0.96f, 1f);

    private static CraftingMenuInteractable openStation;

    private PlayerInventory currentInventory;
    private Vector2 scrollPosition;
    private string feedbackMessage = string.Empty;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;
    private float activeUiScale = 1f;
    private float styleUiScale = -1f;

    public string InteractionPrompt => $"{interactionVerb} at {stationName}";

    private bool IsOpen => openStation == this;

    private void Reset()
    {
        Collider2D stationCollider = GetComponent<Collider2D>();
        stationCollider.isTrigger = true;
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
            CloseMenu();
        }
    }

    private void OnGUI()
    {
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
        GUI.Label(new Rect(panel.x + S(24f), panel.y + S(16f), panel.width - S(48f), S(32f)), stationName, titleStyle);
        GUI.Label(new Rect(panel.x + S(24f), panel.y + S(50f), panel.width - S(48f), S(24f)), feedbackMessage, smallStyle);

        DrawRecipeList(new Rect(panel.x + S(24f), panel.y + S(84f), panel.width - S(48f), panel.height - S(148f)));

        if (GUI.Button(new Rect(panel.xMax - S(130f), panel.yMax - S(48f), S(104f), S(32f)), "Close", buttonStyle))
        {
            CloseMenu();
        }
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        return inventory != null && HasAnyRecipe();
    }

    public void Interact(PlayerInventory inventory)
    {
        if (inventory == null)
        {
            return;
        }

        if (openStation != null && openStation != this)
        {
            openStation.CloseMenu();
        }

        currentInventory = inventory;
        feedbackMessage = string.Empty;
        openStation = this;
    }

    private void DrawRecipeList(Rect rect)
    {
        GUI.Label(new Rect(rect.x, rect.y - S(28f), rect.width, S(24f)), "Recipes", labelStyle);

        if (recipes == null || recipes.Length == 0)
        {
            GUI.Label(new Rect(rect.x + S(12f), rect.y + S(12f), rect.width - S(24f), S(26f)), "No recipes.", smallStyle);
            return;
        }

        int columns = Mathf.Max(1, gridColumns);
        float padding = S(8f);
        float cellSize = (rect.width - padding * (columns + 1)) / columns;
        float cellHeight = cellSize + S(110f);
        int rows = Mathf.CeilToInt(recipes.Length / (float)columns);
        Rect content = new Rect(0f, 0f, rect.width - S(20f), Mathf.Max(rect.height, rows * (cellHeight + padding) + padding));
        scrollPosition = GUI.BeginScrollView(rect, scrollPosition, content, false, true);

        for (int index = 0; index < recipes.Length; index++)
        {
            CraftingRecipe recipe = recipes[index];
            if (recipe == null || recipe.outputItem == null)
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

            DrawRecipeCellBackground(cell);
            SpriteGuiUtility.DrawSprite(InnerRect(new Rect(cell.x, cell.y + S(8f), cell.width, cellSize * 0.58f), S(8f)), recipe.outputItem.icon);
            GUI.Label(new Rect(cell.x + S(8f), cell.y + cellSize * 0.58f + S(12f), cell.width - S(16f), S(26f)), recipe.outputItem.displayName, smallStyle);
            GUI.Label(new Rect(cell.x + S(8f), cell.y + cellSize * 0.58f + S(42f), cell.width - S(16f), S(46f)), BuildIngredientText(recipe), smallStyle);

            bool canCraft = recipe.CanCraft(currentInventory);
            GUI.enabled = canCraft;
            if (GUI.Button(new Rect(cell.x + S(10f), cell.yMax - S(36f), cell.width - S(20f), S(28f)), "Craft", buttonStyle))
            {
                if (recipe.Craft(currentInventory))
                {
                    feedbackMessage = $"Crafted {recipe.outputItem.displayName}.";
                }
            }
            GUI.enabled = true;
        }

        GUI.EndScrollView();
    }

    private string BuildIngredientText(CraftingRecipe recipe)
    {
        if (recipe.ingredients == null || recipe.ingredients.Length == 0)
        {
            return "No ingredients";
        }

        string text = "Need: ";
        for (int index = 0; index < recipe.ingredients.Length; index++)
        {
            CraftingIngredient ingredient = recipe.ingredients[index];
            if (ingredient == null || ingredient.item == null)
            {
                continue;
            }

            if (index > 0)
            {
                text += ", ";
            }

            int owned = currentInventory != null ? currentInventory.GetItemCount(ingredient.item.itemId) : 0;
            text += $"{ingredient.item.displayName} {owned}/{ingredient.quantity}";
        }

        return text;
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

    private void DrawRecipeCellBackground(Rect rect)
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

    private bool HasAnyRecipe()
    {
        if (recipes == null)
        {
            return false;
        }

        foreach (CraftingRecipe recipe in recipes)
        {
            if (recipe != null && recipe.outputItem != null)
            {
                return true;
            }
        }

        return false;
    }

    private void CloseMenu()
    {
        if (openStation == this)
        {
            openStation = null;
        }

        currentInventory = null;
    }

    private void OnDisable()
    {
        CloseMenu();
    }
}
