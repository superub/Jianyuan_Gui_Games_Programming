using UnityEngine;

public class GoddessStatue : MonoBehaviour
{
    [Header("Identity")]
    public string shrineName = "Ashen Goddess Statue";
    public string shrineSubtitle = "Spend ash to grow stronger.";

    [Header("Interaction")]
    public KeyCode interactKey = KeyCode.E;
    public KeyCode closeKey = KeyCode.Escape;
    public float interactionRadius = 2.1f;
    public Vector3 labelWorldOffset = new Vector3(0f, 1.4f, 0f);

    [Header("Visual")]
    public bool generatePlaceholderVisual = false;
    public Color statueColor = Color.white;
    public Rect panelRect = new Rect(0f, 0f, 1180f, 820f);
    public bool useBag3GridArtwork = true;
    public Texture2D bag3GridArtwork;
    public Color gridFallbackTint = new Color(0.025f, 0.02f, 0.04f, 0.94f);
    public Color slotTint = new Color(0.08f, 0.065f, 0.12f, 0.68f);
    public Color slotHoverTint = new Color(0.5f, 0.18f, 0.78f, 0.46f);
    public Color textColor = new Color(0.88f, 0.84f, 0.96f, 1f);

    [Header("Save")]
    public bool allowSaving = true;
    public float saveFeedbackDuration = 2f;

    private static GoddessStatue activeStatue;
    private static Sprite generatedSprite;

    private Transform player;
    private Rigidbody2D playerRb;
    private PlayerMovement playerMovement;
    private PlayerCombat playerCombat;
    private PlayerHealth playerHealth;
    private PlayerResources playerResources;
    private PlayerProgression playerProgression;
    private string saveFeedbackText;
    private float saveFeedbackClearTime;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle cardTitleStyle;
    private GUIStyle cardBodyStyle;
    private GUIStyle cardSmallStyle;
    private GUIStyle buttonStyle;

    public static bool HasOpenPanel => activeStatue != null;
    public bool IsOpen => activeStatue == this;

    private void Reset()
    {
        ResolveBag3Artwork();

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            if (string.IsNullOrEmpty(spriteRenderer.sortingLayerName) || spriteRenderer.sortingLayerName == "Default")
            {
                spriteRenderer.sortingLayerName = "NPC";
            }

            if (spriteRenderer.sortingOrder == 0)
            {
                spriteRenderer.sortingOrder = 4;
            }
        }
    }

    private void Awake()
    {
        ResolveBag3Artwork();
        EnsureVisual();
        FindPlayer();
    }

    private void Update()
    {
        if (player == null)
        {
            FindPlayer();
            return;
        }

        bool inRange = IsPlayerInRange();
        if (!inRange && IsOpen)
        {
            ClosePanel();
            return;
        }

        if (IsOpen && Input.GetKeyDown(closeKey))
        {
            UiInputBlocker.ConsumeEscapeThisFrame();
            ClosePanel();
            return;
        }

        if (!inRange)
        {
            return;
        }

        if (Input.GetKeyDown(interactKey))
        {
            if (IsOpen)
            {
                ClosePanel();
            }
            else
            {
                OpenPanel();
            }
        }
    }

    private void OnGUI()
    {
        if (Camera.main == null || player == null)
        {
            return;
        }

        Vector3 screenWorldPosition = transform.position + labelWorldOffset;
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(screenWorldPosition);

        if (screenPosition.z > 0f && IsPlayerInRange() && !IsOpen)
        {
            Rect titleRect = new Rect(screenPosition.x - 110f, Screen.height - screenPosition.y - 32f, 220f, 22f);
            GUI.Label(titleRect, shrineName);

            Rect promptRect = new Rect(screenPosition.x - 90f, Screen.height - screenPosition.y - 10f, 180f, 22f);
            GUI.Label(promptRect, $"[{interactKey}] Pray");
        }

        if (!IsOpen || playerProgression == null || playerHealth == null || playerCombat == null || playerResources == null || playerMovement == null)
        {
            return;
        }

        EnsureStyles();

        float panelWidth = Mathf.Min(Mathf.Max(1180f, panelRect.width), Screen.width * 0.92f);
        float panelHeight = Mathf.Min(Mathf.Max(820f, panelRect.height), Screen.height * 0.9f);
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        DrawBag3Panel(panel);
        GUI.Label(new Rect(panel.x + 36f, panel.y + 24f, panel.width - 72f, 34f), shrineName, titleStyle);
        GUI.Label(new Rect(panel.x + 36f, panel.y + 62f, panel.width - 72f, 26f), $"{shrineSubtitle}  Ash Essence: {playerProgression.AshEssence}", subtitleStyle);

        DrawUpgradeBlock(panel, 0, "Vitality", $"Max Health: {playerHealth.MaxHealth}", PlayerProgression.UpgradeType.Vitality, "+max health");
        DrawUpgradeBlock(panel, 1, "Mind", $"Mana: {playerResources.MaxMana}  Spell +{playerProgression.SpellDamageBonus}", PlayerProgression.UpgradeType.Mind, "+mana and spell damage");
        DrawUpgradeBlock(panel, 2, "Fortitude", $"Defense: {playerHealth.Defense}  Poise: {playerResources.MaxPoise}", PlayerProgression.UpgradeType.Fortitude, "+defense and poise");
        DrawUpgradeBlock(panel, 3, "Endurance", $"Stamina: {playerResources.MaxStamina}", PlayerProgression.UpgradeType.Endurance, "+max stamina");
        DrawUpgradeBlock(panel, 4, "Agility", $"Move Speed +{playerProgression.MoveSpeedBonus:0.##}", PlayerProgression.UpgradeType.Agility, "+move speed");
        DrawUpgradeBlock(panel, 5, "Strength", $"Attack: {playerCombat.TotalAttackDamage}  Poise DMG +{playerProgression.PoiseDamageBonus:0.#}", PlayerProgression.UpgradeType.Strength, "+attack and poise damage");

        DrawSkillTree(panel);
        DrawSaveBlock(panel);

        GUI.Label(new Rect(panel.x + 36f, panel.yMax - 38f, panel.width - 72f, 26f), $"Press {closeKey} to close", subtitleStyle);
    }

    private void DrawUpgradeBlock(Rect panel, int index, string title, string valueLabel, PlayerProgression.UpgradeType type, string description)
    {
        const int columns = 3;
        float areaX = panel.x + 36f;
        float areaY = panel.y + 108f;
        float areaWidth = panel.width - 72f;
        float gap = 16f;
        float cardWidth = (areaWidth - gap * (columns - 1)) / columns;
        float cardHeight = 126f;
        int row = index / columns;
        int column = index % columns;
        Rect card = new Rect(
            areaX + column * (cardWidth + gap),
            areaY + row * (cardHeight + gap),
            cardWidth,
            cardHeight);

        int level = playerProgression.GetLevel(type);
        int cost = playerProgression.GetUpgradeCost(type);
        bool canUpgrade = level < playerProgression.maxUpgradeLevel && playerProgression.AshEssence >= cost;

        DrawCardBackground(card);
        GUI.Label(new Rect(card.x + 12f, card.y + 10f, card.width - 24f, 24f), $"{title}  Lv.{level}", cardTitleStyle);
        GUI.Label(new Rect(card.x + 12f, card.y + 40f, card.width - 24f, 24f), valueLabel, cardBodyStyle);
        GUI.Label(new Rect(card.x + 12f, card.y + 66f, card.width - 24f, 20f), description, cardSmallStyle);

        bool previousEnabled = GUI.enabled;
        GUI.enabled = canUpgrade;
        if (GUI.Button(new Rect(card.x + 16f, card.yMax - 38f, card.width - 32f, 30f), $"Upgrade ({cost})", buttonStyle))
        {
            playerProgression.TryUpgrade(type);
        }

        GUI.enabled = previousEnabled;
    }

    private void DrawSkillTree(Rect panel)
    {
        float headerTop = panel.y + 398f;
        GUI.Label(new Rect(panel.x + 36f, headerTop, panel.width - 72f, 30f), "Skill Tree", titleStyle);

        DrawSkillBlock(panel, 0, PlayerProgression.SkillType.Dash);
        DrawSkillBlock(panel, 1, PlayerProgression.SkillType.DoubleJump);
        DrawSkillBlock(panel, 2, PlayerProgression.SkillType.Combo2);
        DrawSkillBlock(panel, 3, PlayerProgression.SkillType.Combo3);
        DrawSkillBlock(panel, 4, PlayerProgression.SkillType.EnchantedStrike);
        DrawSkillBlock(panel, 5, PlayerProgression.SkillType.ChargeAttack);
        DrawSkillBlock(panel, 6, PlayerProgression.SkillType.SwordWave);
        DrawSkillBlock(panel, 7, PlayerProgression.SkillType.Ultimate);
    }

    private void DrawSkillBlock(Rect panel, int index, PlayerProgression.SkillType skill)
    {
        const int columns = 4;
        float areaX = panel.x + 36f;
        float areaY = panel.y + 438f;
        float areaWidth = panel.width - 72f;
        float gap = 14f;
        float cardWidth = (areaWidth - gap * (columns - 1)) / columns;
        float cardHeight = 112f;
        int row = index / columns;
        int column = index % columns;
        Rect card = new Rect(
            areaX + column * (cardWidth + gap),
            areaY + row * (cardHeight + gap),
            cardWidth,
            cardHeight);

        bool unlocked = playerProgression.HasSkill(skill);
        bool prerequisitesMet = playerProgression.MeetsSkillPrerequisites(skill);
        int cost = playerProgression.GetSkillCost(skill);
        bool canUnlock = playerProgression.CanUnlockSkill(skill);

        DrawCardBackground(card);
        GUI.Label(new Rect(card.x + 10f, card.y + 10f, card.width - 20f, 24f), unlocked ? $"{playerProgression.GetSkillName(skill)}  Unlocked" : playerProgression.GetSkillName(skill), cardTitleStyle);
        GUI.Label(new Rect(card.x + 10f, card.y + 38f, card.width - 20f, 34f), prerequisitesMet ? playerProgression.GetSkillDescription(skill) : "Requires previous skill.", cardSmallStyle);

        bool previousEnabled = GUI.enabled;
        GUI.enabled = canUnlock;
        string buttonLabel = unlocked ? "Unlocked" : $"Unlock ({cost})";
        if (GUI.Button(new Rect(card.x + 14f, card.yMax - 36f, card.width - 28f, 28f), buttonLabel, buttonStyle))
        {
            playerProgression.TryUnlockSkill(skill);
        }

        GUI.enabled = previousEnabled;
    }

    private void DrawSaveBlock(Rect panel)
    {
        if (!allowSaving)
        {
            return;
        }

        float top = panel.y + 690f;
        Rect savePanel = new Rect(panel.x + 36f, top, panel.width - 72f, 72f);
        DrawCardBackground(savePanel);
        GUI.Label(new Rect(savePanel.x + 16f, savePanel.y + 10f, 180f, 24f), "Save Game", cardTitleStyle);
        GUI.Label(new Rect(savePanel.x + 210f, savePanel.y + 12f, 330f, 22f), "Choose a slot to save current progress", cardSmallStyle);

        float buttonTop = savePanel.y + 34f;
        float buttonWidth = (savePanel.width - 234f) / GameSaveSystem.MaxSaveSlots;
        for (int slot = 1; slot <= GameSaveSystem.MaxSaveSlots; slot++)
        {
            float buttonX = savePanel.x + 210f + (slot - 1) * (buttonWidth + 8f);
            if (GUI.Button(new Rect(buttonX, buttonTop, buttonWidth, 30f), $"Save Slot {slot}", buttonStyle))
            {
                SaveToSlot(slot);
            }
        }

        if (!string.IsNullOrEmpty(saveFeedbackText))
        {
            if (Time.unscaledTime > saveFeedbackClearTime)
            {
                saveFeedbackText = string.Empty;
            }
            else
            {
                GUI.Label(new Rect(savePanel.x + 16f, savePanel.y + 40f, 180f, 22f), saveFeedbackText, cardSmallStyle);
            }
        }
    }

    private void SaveToSlot(int saveSlot)
    {
        RestAtStatue();

        GameSaveSystem saveSystem = GameSaveSystem.EnsureInstance();
        bool saved = saveSystem.SaveCurrentGame(saveSlot);

        saveFeedbackText = saved
            ? $"Rested and saved to Slot {saveSlot}."
            : "Save failed. Player data is not ready.";
        saveFeedbackClearTime = Time.unscaledTime + Mathf.Max(0.2f, saveFeedbackDuration);
    }

    private void RestAtStatue()
    {
        playerHealth?.RestoreToFull();
        playerResources?.RestoreAll();
        StatueRespawnManager.RefreshAll();
    }

    private void DrawBag3Panel(Rect rect)
    {
        if (useBag3GridArtwork && bag3GridArtwork != null)
        {
            GUI.DrawTexture(rect, bag3GridArtwork, ScaleMode.StretchToFill, true);
            return;
        }

        DrawTintRect(rect, gridFallbackTint);
        DrawTintRect(InnerRect(rect, 16f), new Color(0.11f, 0.08f, 0.15f, 0.36f));
    }

    private void DrawCardBackground(Rect rect)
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
        if (titleStyle != null)
        {
            return;
        }

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 16,
            normal = { textColor = textColor }
        };

        cardTitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        cardBodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            normal = { textColor = textColor }
        };

        cardSmallStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 13,
            wordWrap = true,
            normal = { textColor = textColor }
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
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

    private void OpenPanel()
    {
        if (activeStatue != null && activeStatue != this)
        {
            activeStatue.ClosePanel();
        }

        activeStatue = this;
        RestAtStatue();

        saveFeedbackText = "Rested. Health, mana, stamina, poise, enemies and resources refreshed.";
        saveFeedbackClearTime = Time.unscaledTime + Mathf.Max(0.2f, saveFeedbackDuration);

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = false;
        }

        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
        }
    }

    private void ClosePanel()
    {
        if (activeStatue == this)
        {
            activeStatue = null;
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = true;
        }
    }

    private bool IsPlayerInRange()
    {
        return player != null && Vector2.Distance(transform.position, player.position) <= interactionRadius;
    }

    private void FindPlayer()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerHealth == null)
        {
            return;
        }

        player = playerHealth.transform;
        playerRb = player.GetComponent<Rigidbody2D>();
        playerMovement = player.GetComponent<PlayerMovement>();
        playerCombat = player.GetComponent<PlayerCombat>();
        playerResources = PlayerResources.GetOrAdd(player.gameObject);
        playerProgression = PlayerProgression.GetOrAdd(player.gameObject);
    }

    private void EnsureVisual()
    {
        if (!generatePlaceholderVisual)
        {
            return;
        }

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        if (spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = GetGeneratedSprite();
        }

        spriteRenderer.color = statueColor;
        spriteRenderer.sortingOrder = 4;

        if (string.IsNullOrEmpty(spriteRenderer.sortingLayerName) || spriteRenderer.sortingLayerName == "Default")
        {
            spriteRenderer.sortingLayerName = "NPC";
        }

        if (transform.localScale == Vector3.one)
        {
            transform.localScale = new Vector3(0.9f, 1.6f, 1f);
        }
    }

    private static Sprite GetGeneratedSprite()
    {
        if (generatedSprite != null)
        {
            return generatedSprite;
        }

        generatedSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
            new Vector2(0.5f, 0.5f),
            32f);

        return generatedSprite;
    }

    private void OnDisable()
    {
        if (activeStatue == this)
        {
            activeStatue = null;
        }
    }
}
