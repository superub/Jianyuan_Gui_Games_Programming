using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class PlayerHUD : MonoBehaviour
{
    [Header("References")]
    public PlayerHealth playerHealth;
    public RectTransform healthFill;
    public RectTransform staminaFill;
    public RectTransform manaFill;
    public GameObject gameOverPanel;
    public Text ashEssenceText;

    [Header("Resource HUD")]
    public RectTransform resourceBarsRoot;
    public Vector2 resourceHudOffset = new Vector2(24f, -22f);
    public Vector2 healthBarSize = new Vector2(360f, 20f);
    public Vector2 secondaryBarSize = new Vector2(240f, 12f);
    public float resourceBarSpacing = 10f;
    public bool useGothicResourceHud = true;
    public bool showGothicResourceFrame = false;
    public bool showAshEssenceLabel = false;
    public Vector2 gothicHudFrameSize = new Vector2(465f, 125f);
    public Vector2 gothicBarsOffset = new Vector2(110f, -34f);
    public Color gothicGlowColor = new Color(0.45f, 0.14f, 0.8f, 0.24f);

    [Header("Death Screen")]
    public string startMenuSceneName = "StartMenu";
    public float defaultDeathAnimationDelay = 0.45f;
    public float deathScreenFadeDuration = 0.5f;
    public KeyCode restartKey = KeyCode.R;
    public KeyCode returnToMenuKey = KeyCode.M;
    public KeyCode quitKey = KeyCode.Q;

    private bool isShowingGameOver;
    private bool isDeathScreenInteractive;
    private Coroutine gameOverRoutine;
    private CanvasGroup gameOverCanvasGroup;
    private Text gameOverTitleText;
    private Text gameOverSubtitleText;
    private Text gameOverHintText;
    private Button restartButton;
    private Button menuButton;
    private Button quitButton;
    private PlayerProgression playerProgression;
    private PlayerResources playerResources;
    private Shader gothicFillShader;

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindObjectOfType<PlayerHealth>();
        }

        EnsureEventSystem();
        EnsureCanvasScaling();
        EnsureGameOverScreen();
        HideGameOverImmediate();
        BindPlayer();
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= OnHealthChanged;
            playerHealth.Died -= OnPlayerDied;
        }

        if (playerProgression != null)
        {
            playerProgression.ProgressionChanged -= OnProgressionChanged;
        }

        if (playerResources != null)
        {
            playerResources.StaminaChanged -= OnStaminaChanged;
            playerResources.ManaChanged -= OnManaChanged;
        }

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }
    }

    private void Update()
    {
        if (!isShowingGameOver || !isDeathScreenInteractive)
        {
            return;
        }

        if (Input.GetKeyDown(restartKey))
        {
            RestartScene();
            return;
        }

        if (Input.GetKeyDown(returnToMenuKey) && CanLoadStartMenu())
        {
            ReturnToStartMenu();
            return;
        }

        if (Input.GetKeyDown(quitKey))
        {
            QuitGame();
        }
    }

    private void BindPlayer()
    {
        if (playerHealth == null)
        {
            return;
        }

        playerHealth.HealthChanged -= OnHealthChanged;
        playerHealth.Died -= OnPlayerDied;
        playerHealth.HealthChanged += OnHealthChanged;
        playerHealth.Died += OnPlayerDied;
        playerProgression = PlayerProgression.GetOrAdd(playerHealth.gameObject);
        playerResources = PlayerResources.GetOrAdd(playerHealth.gameObject);
        if (playerProgression != null)
        {
            playerProgression.ProgressionChanged -= OnProgressionChanged;
            playerProgression.ProgressionChanged += OnProgressionChanged;
        }

        if (playerResources != null)
        {
            playerResources.StaminaChanged -= OnStaminaChanged;
            playerResources.ManaChanged -= OnManaChanged;
            playerResources.StaminaChanged += OnStaminaChanged;
            playerResources.ManaChanged += OnManaChanged;
        }

        EnsureResourceBars();
        if (showAshEssenceLabel)
        {
            EnsureAshEssenceLabel();
        }
        else if (ashEssenceText != null)
        {
            ashEssenceText.gameObject.SetActive(false);
        }

        OnHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        if (playerResources != null)
        {
            OnStaminaChanged(playerResources.CurrentStamina, playerResources.MaxStamina);
            OnManaChanged(playerResources.CurrentMana, playerResources.MaxMana);
        }
        OnProgressionChanged();
    }

    private void OnHealthChanged(int currentHealth, int maxHealth)
    {
        if (healthFill == null)
        {
            return;
        }

        SetBarFill(healthFill, currentHealth, maxHealth);
    }

    private void OnStaminaChanged(float currentStamina, float maxStamina)
    {
        SetBarFill(staminaFill, currentStamina, maxStamina);
    }

    private void OnManaChanged(float currentMana, float maxMana)
    {
        SetBarFill(manaFill, currentMana, maxMana);
    }

    private void OnProgressionChanged()
    {
        if (!showAshEssenceLabel)
        {
            if (ashEssenceText != null)
            {
                ashEssenceText.gameObject.SetActive(false);
            }

            return;
        }

        if (ashEssenceText == null)
        {
            EnsureAshEssenceLabel();
        }

        if (ashEssenceText == null || playerProgression == null)
        {
            return;
        }

        ashEssenceText.text = $"Ash: {playerProgression.AshEssence}";
    }

    private void OnPlayerDied()
    {
        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
        }

        EnsureGameOverScreen();
        gameOverRoutine = StartCoroutine(ShowGameOverAfterDeathAnimation());
    }

    private IEnumerator ShowGameOverAfterDeathAnimation()
    {
        isShowingGameOver = true;
        isDeathScreenInteractive = false;

        HideGameOverImmediate();
        float delay = GetDeathAnimationDelay();
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        gameOverPanel.SetActive(true);
        gameOverCanvasGroup.blocksRaycasts = true;

        float fadeDuration = Mathf.Max(0.01f, deathScreenFadeDuration);
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            gameOverCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        gameOverCanvasGroup.alpha = 1f;
        gameOverCanvasGroup.interactable = true;
        isDeathScreenInteractive = true;
        gameOverRoutine = null;
    }

    private float GetDeathAnimationDelay()
    {
        float delay = Mathf.Max(0f, defaultDeathAnimationDelay);
        Animator animator = playerHealth != null ? playerHealth.GetComponent<Animator>() : null;
        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller == null)
        {
            return delay;
        }

        AnimationClip[] clips = controller.animationClips;
        foreach (AnimationClip clip in clips)
        {
            if (clip == null)
            {
                continue;
            }

            if (clip.name == "Player_Dead" || clip.name == "Dead" || clip.name.Contains("Dead"))
            {
                delay = Mathf.Max(delay, clip.length);
            }
        }

        return delay;
    }

    private void EnsureGameOverScreen()
    {
        if (gameOverPanel == null)
        {
            gameOverPanel = new GameObject("GameOverPanel");
            gameOverPanel.layer = LayerMask.NameToLayer("UI");

            RectTransform panelRect = gameOverPanel.AddComponent<RectTransform>();
            panelRect.SetParent(transform, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
        }

        if (gameOverPanel.transform.Find("Message") != null)
        {
            gameOverPanel.transform.Find("Message").gameObject.SetActive(false);
        }

        Image overlay = gameOverPanel.GetComponent<Image>();
        if (overlay == null)
        {
            overlay = gameOverPanel.AddComponent<Image>();
        }

        overlay.color = new Color(0.02f, 0.015f, 0.02f, 0.82f);

        gameOverCanvasGroup = gameOverPanel.GetComponent<CanvasGroup>();
        if (gameOverCanvasGroup == null)
        {
            gameOverCanvasGroup = gameOverPanel.AddComponent<CanvasGroup>();
        }

        RectTransform rootRect = gameOverPanel.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        RectTransform frame = GetOrCreateRect("Frame", gameOverPanel.transform, new Vector2(760f, 360f), Vector2.zero);
        Image frameImage = GetOrAdd<Image>(frame.gameObject);
        frameImage.color = new Color(0.11f, 0.08f, 0.07f, 0.92f);

        Outline frameOutline = GetOrAdd<Outline>(frame.gameObject);
        frameOutline.effectColor = new Color(0.46f, 0.29f, 0.18f, 0.65f);
        frameOutline.effectDistance = new Vector2(2f, -2f);

        RectTransform topGlow = GetOrCreateRect("TopGlow", frame, new Vector2(640f, 4f), new Vector2(0f, 118f));
        Image topGlowImage = GetOrAdd<Image>(topGlow.gameObject);
        topGlowImage.color = new Color(0.86f, 0.52f, 0.28f, 0.8f);

        RectTransform bottomGlow = GetOrCreateRect("BottomGlow", frame, new Vector2(640f, 2f), new Vector2(0f, -118f));
        Image bottomGlowImage = GetOrAdd<Image>(bottomGlow.gameObject);
        bottomGlowImage.color = new Color(0.56f, 0.24f, 0.13f, 0.45f);

        gameOverTitleText = BuildText(
            "Title",
            frame,
            "ASHES CLAIMED YOU",
            42,
            FontStyle.Bold,
            new Color(0.93f, 0.82f, 0.67f, 1f),
            new Vector2(0f, 92f),
            new Vector2(620f, 60f));

        gameOverSubtitleText = BuildText(
            "Subtitle",
            frame,
            "The last ember fades, but not the vow.",
            21,
            FontStyle.Italic,
            new Color(0.75f, 0.67f, 0.6f, 0.96f),
            new Vector2(0f, 46f),
            new Vector2(620f, 34f));

        RectTransform divider = GetOrCreateRect("Divider", frame, new Vector2(420f, 2f), new Vector2(0f, 12f));
        Image dividerImage = GetOrAdd<Image>(divider.gameObject);
        dividerImage.color = new Color(0.58f, 0.34f, 0.2f, 0.5f);

        gameOverHintText = BuildText(
            "Hint",
            frame,
            BuildHintText(),
            18,
            FontStyle.Normal,
            new Color(0.88f, 0.83f, 0.77f, 0.96f),
            new Vector2(0f, -56f),
            new Vector2(620f, 58f));

        RectTransform buttonRow = GetOrCreateRect("ButtonRow", frame, new Vector2(620f, 60f), new Vector2(0f, -128f));
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(buttonRow.gameObject);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        restartButton = BuildButton(buttonRow, "ReviveButton", "Rise Again", RestartScene);
        menuButton = BuildButton(buttonRow, "MenuButton", "Return To Menu", ReturnToStartMenu);
        quitButton = BuildButton(buttonRow, "QuitButton", "Quit", QuitGame);

        if (menuButton != null)
        {
            menuButton.gameObject.SetActive(CanLoadStartMenu());
        }
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.layer = LayerMask.NameToLayer("UI");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private void EnsureAshEssenceLabel()
    {
        if (resourceBarsRoot == null)
        {
            EnsureResourceBars();
        }

        RectTransform labelRect;
        if (ashEssenceText != null)
        {
            labelRect = ashEssenceText.GetComponent<RectTransform>();
        }
        else
        {
            MoveExistingHudBarIntoResourceRoot("AshEssenceText");
            labelRect = GetOrCreateRect("AshEssenceText", resourceBarsRoot, new Vector2(180f, 24f), Vector2.zero);
            ashEssenceText = GetOrAdd<Text>(labelRect.gameObject);
        }

        if (labelRect.parent != resourceBarsRoot)
        {
            labelRect.SetParent(resourceBarsRoot, false);
        }

        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(0f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.sizeDelta = new Vector2(180f, 24f);
        float labelY = useGothicResourceHud ? -gothicHudFrameSize.y - 8f : -GetResourceBarsHeight() - 5f;
        labelRect.anchoredPosition = new Vector2(0f, labelY);
        labelRect.localScale = Vector3.one;

        ashEssenceText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        ashEssenceText.fontSize = 17;
        ashEssenceText.fontStyle = FontStyle.Bold;
        ashEssenceText.alignment = TextAnchor.UpperLeft;
        ashEssenceText.color = new Color(0.95f, 0.87f, 0.7f, 1f);
        ashEssenceText.text = "Ash: 0";

        Shadow shadow = GetOrAdd<Shadow>(labelRect.gameObject);
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private void EnsureResourceBars()
    {
        EnsureCanvasScaling();

        Vector2 styledHealthSize = GetStyledHealthBarSize();
        Vector2 styledSecondarySize = GetStyledSecondaryBarSize();
        Vector2 rootSize = useGothicResourceHud && showGothicResourceFrame
            ? gothicHudFrameSize
            : new Vector2(Mathf.Max(styledHealthSize.x, styledSecondarySize.x), GetResourceBarsHeight() + 30f);

        resourceBarsRoot = GetOrCreateRect("PlayerResourceBars", transform, rootSize, resourceHudOffset);
        resourceBarsRoot.anchorMin = new Vector2(0f, 1f);
        resourceBarsRoot.anchorMax = new Vector2(0f, 1f);
        resourceBarsRoot.pivot = new Vector2(0f, 1f);
        resourceBarsRoot.localScale = Vector3.one;

        MoveExistingHudBarIntoResourceRoot("HealthBar");
        MoveExistingHudBarIntoResourceRoot("StaminaBar");
        MoveExistingHudBarIntoResourceRoot("ManaBar");

        RectTransform barsParent = resourceBarsRoot;
        Vector2 firstBarPosition = Vector2.zero;
        if (useGothicResourceHud && showGothicResourceFrame)
        {
            EnsureGothicHudFrame(resourceBarsRoot);
            barsParent = GetOrCreateRect("Bars", resourceBarsRoot, new Vector2(styledHealthSize.x + 60f, GetResourceBarsHeight()), gothicBarsOffset);
            barsParent.anchorMin = new Vector2(0f, 1f);
            barsParent.anchorMax = new Vector2(0f, 1f);
            barsParent.pivot = new Vector2(0f, 1f);
            MoveExistingBarIntoParent("HealthBar", barsParent);
            MoveExistingBarIntoParent("StaminaBar", barsParent);
            MoveExistingBarIntoParent("ManaBar", barsParent);
        }

        float manaY = -styledHealthSize.y - resourceBarSpacing;
        float staminaY = manaY - styledSecondarySize.y - resourceBarSpacing;

        healthFill = BuildHudBar("HealthBar", barsParent, firstBarPosition, styledHealthSize, new Color(0.95f, 0.06f, 0.14f, 1f));
        manaFill = BuildHudBar("ManaBar", barsParent, new Vector2(0f, manaY), styledSecondarySize, new Color(0.32f, 0.28f, 1f, 1f));
        staminaFill = BuildHudBar("StaminaBar", barsParent, new Vector2(0f, staminaY), styledSecondarySize, new Color(0.12f, 0.82f, 0.34f, 1f));
    }

    private RectTransform BuildHudBar(string name, Transform parent, Vector2 anchoredPosition, Vector2 size, Color fillColor)
    {
        RectTransform backgroundRect = GetOrCreateRect(name, parent, size, anchoredPosition);
        backgroundRect.anchorMin = new Vector2(0f, 1f);
        backgroundRect.anchorMax = new Vector2(0f, 1f);
        backgroundRect.pivot = new Vector2(0f, 1f);

        Image background = GetOrAdd<Image>(backgroundRect.gameObject);
        background.color = useGothicResourceHud ? new Color(0.025f, 0.018f, 0.026f, 0.96f) : new Color(0.03f, 0.025f, 0.02f, 0.8f);
        background.raycastTarget = false;

        Outline outline = GetOrAdd<Outline>(backgroundRect.gameObject);
        outline.effectColor = useGothicResourceHud ? new Color(0.02f, 0.005f, 0.035f, 0.95f) : new Color(0f, 0f, 0f, 0.55f);
        outline.effectDistance = useGothicResourceHud ? new Vector2(3f, -3f) : new Vector2(1f, -1f);

        if (useGothicResourceHud)
        {
            EnsureGothicBarDecoration(backgroundRect, size, fillColor);
        }

        RectTransform fillRect = GetOrCreateRect("Fill", backgroundRect, size - new Vector2(2f, 2f), Vector2.zero);
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        float inset = useGothicResourceHud ? Mathf.Max(3f, size.y * 0.22f) : 1f;
        fillRect.offsetMin = new Vector2(inset, inset);
        fillRect.offsetMax = new Vector2(-inset, -inset);

        Image fill = GetOrAdd<Image>(fillRect.gameObject);
        fill.color = fillColor;
        fill.material = useGothicResourceHud ? CreateGothicFillMaterial(fillColor, size) : null;
        fill.raycastTarget = false;
        fillRect.SetAsLastSibling();
        return fillRect;
    }

    private float GetResourceBarsHeight()
    {
        Vector2 styledHealthSize = GetStyledHealthBarSize();
        Vector2 styledSecondarySize = GetStyledSecondaryBarSize();
        return styledHealthSize.y + styledSecondarySize.y * 2f + resourceBarSpacing * 2f;
    }

    private Vector2 GetStyledHealthBarSize()
    {
        if (!useGothicResourceHud)
        {
            return healthBarSize;
        }

        return new Vector2(Mathf.Max(healthBarSize.x, 360f), Mathf.Max(healthBarSize.y, 20f));
    }

    private Vector2 GetStyledSecondaryBarSize()
    {
        if (!useGothicResourceHud)
        {
            return secondaryBarSize;
        }

        return new Vector2(Mathf.Max(secondaryBarSize.x, 240f), Mathf.Max(secondaryBarSize.y, 12f));
    }

    private void EnsureGothicHudFrame(RectTransform root)
    {
        RectTransform outerGlow = GetOrCreateRect("PurpleOuterGlow", root, gothicHudFrameSize + new Vector2(36f, 28f), new Vector2(0f, 0f));
        outerGlow.anchorMin = new Vector2(0f, 1f);
        outerGlow.anchorMax = new Vector2(0f, 1f);
        outerGlow.pivot = new Vector2(0f, 1f);
        Image glowImage = GetOrAdd<Image>(outerGlow.gameObject);
        glowImage.color = gothicGlowColor;
        glowImage.raycastTarget = false;
        outerGlow.SetAsFirstSibling();

        RectTransform plate = GetOrCreateRect("GothicBackPlate", root, gothicHudFrameSize, Vector2.zero);
        plate.anchorMin = new Vector2(0f, 1f);
        plate.anchorMax = new Vector2(0f, 1f);
        plate.pivot = new Vector2(0f, 1f);
        Image plateImage = GetOrAdd<Image>(plate.gameObject);
        plateImage.color = new Color(0.035f, 0.028f, 0.04f, 0.9f);
        plateImage.raycastTarget = false;

        Outline plateOutline = GetOrAdd<Outline>(plate.gameObject);
        plateOutline.effectColor = new Color(0.16f, 0.08f, 0.24f, 0.95f);
        plateOutline.effectDistance = new Vector2(4f, -4f);

        RectTransform leftTower = GetOrCreateRect("LeftGothicTower", root, new Vector2(76f, 106f), new Vector2(10f, -8f));
        leftTower.anchorMin = new Vector2(0f, 1f);
        leftTower.anchorMax = new Vector2(0f, 1f);
        leftTower.pivot = new Vector2(0f, 1f);
        Image towerImage = GetOrAdd<Image>(leftTower.gameObject);
        towerImage.color = new Color(0.025f, 0.02f, 0.032f, 0.98f);
        towerImage.raycastTarget = false;
        Outline towerOutline = GetOrAdd<Outline>(leftTower.gameObject);
        towerOutline.effectColor = new Color(0.22f, 0.12f, 0.32f, 1f);
        towerOutline.effectDistance = new Vector2(3f, -3f);

        BuildFrameLine("TopRuneLine", root, new Vector2(gothicHudFrameSize.x - 124f, 3f), new Vector2(96f, -16f), new Color(0.36f, 0.18f, 0.52f, 0.58f));
        BuildDiamond("CenterGem", root, new Vector2(22f, 22f), new Vector2(238f, -7f), new Color(0.72f, 0.18f, 0.95f, 0.85f));
    }

    private void EnsureGothicBarDecoration(RectTransform bar, Vector2 size, Color accentColor)
    {
        RectTransform glow = GetOrCreateRect("BarGlow", bar, size + new Vector2(22f, 16f), Vector2.zero);
        glow.anchorMin = new Vector2(0.5f, 0.5f);
        glow.anchorMax = new Vector2(0.5f, 0.5f);
        Image glowImage = GetOrAdd<Image>(glow.gameObject);
        glowImage.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.18f);
        glowImage.raycastTarget = false;
        glow.SetAsFirstSibling();

        BuildFrameLine("TopEdge", bar, new Vector2(size.x + 12f, 3f), new Vector2(-6f, -2f), Darken(accentColor, 0.45f));
        BuildFrameLine("BottomEdge", bar, new Vector2(size.x + 12f, 3f), new Vector2(-6f, -size.y + 2f), Darken(accentColor, 0.35f));
        BuildDiamond("LeftArrow", bar, new Vector2(size.y * 1.55f, size.y * 1.55f), new Vector2(-size.y * 0.55f, -size.y * 0.5f), Darken(accentColor, 0.6f));
        BuildDiamond("RightArrow", bar, new Vector2(size.y * 1.55f, size.y * 1.55f), new Vector2(size.x - size.y * 0.22f, -size.y * 0.5f), Darken(accentColor, 0.6f));

        int segmentCount = size.x > 360f ? 28 : 8;
        for (int index = 1; index < segmentCount; index++)
        {
            float x = size.x * index / segmentCount;
            RectTransform tick = GetOrCreateRect($"Tick_{index:00}", bar, new Vector2(2f, size.y * 0.82f), new Vector2(x, -size.y * 0.5f));
            tick.anchorMin = new Vector2(0f, 1f);
            tick.anchorMax = new Vector2(0f, 1f);
            tick.pivot = new Vector2(0.5f, 0.5f);
            Image tickImage = GetOrAdd<Image>(tick.gameObject);
            tickImage.color = new Color(0.01f, 0.006f, 0.012f, 0.78f);
            tickImage.raycastTarget = false;
            tick.SetAsLastSibling();
        }
    }

    private void BuildFrameLine(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        RectTransform line = GetOrCreateRect(name, parent, size, position);
        line.anchorMin = new Vector2(0f, 1f);
        line.anchorMax = new Vector2(0f, 1f);
        line.pivot = new Vector2(0f, 1f);
        Image image = GetOrAdd<Image>(line.gameObject);
        image.color = color;
        image.raycastTarget = false;
    }

    private void BuildDiamond(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        RectTransform diamond = GetOrCreateRect(name, parent, size, position);
        diamond.anchorMin = new Vector2(0f, 1f);
        diamond.anchorMax = new Vector2(0f, 1f);
        diamond.pivot = new Vector2(0.5f, 0.5f);
        diamond.localEulerAngles = new Vector3(0f, 0f, 45f);
        Image image = GetOrAdd<Image>(diamond.gameObject);
        image.color = color;
        image.raycastTarget = false;
        Outline outline = GetOrAdd<Outline>(diamond.gameObject);
        outline.effectColor = new Color(0.02f, 0.005f, 0.03f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private Material CreateGothicFillMaterial(Color fillColor, Vector2 size)
    {
        if (gothicFillShader == null)
        {
            gothicFillShader = Shader.Find("AshenSpire/UI/GothicResourceFill");
        }

        if (gothicFillShader == null)
        {
            return null;
        }

        Material material = new Material(gothicFillShader)
        {
            name = $"Gothic {fillColor} Fill"
        };

        material.SetColor("_Color", Brighten(fillColor, 1.18f));
        material.SetColor("_SecondColor", Darken(fillColor, 0.38f));
        material.SetColor("_GlowColor", Brighten(fillColor, 1.55f));
        material.SetFloat("_SegmentCount", size.x > 360f ? 28f : 8f);
        material.SetFloat("_SegmentWidth", size.x > 360f ? 0.015f : 0.02f);
        material.SetFloat("_ShineStrength", size.x > 360f ? 0.75f : 0.58f);
        material.SetFloat("_ShineSpeed", size.x > 360f ? 0.42f : 0.58f);
        material.SetFloat("_PulseStrength", 0.08f);
        return material;
    }

    private static Color Brighten(Color color, float multiplier)
    {
        return new Color(
            Mathf.Clamp01(color.r * multiplier),
            Mathf.Clamp01(color.g * multiplier),
            Mathf.Clamp01(color.b * multiplier),
            color.a);
    }

    private static Color Darken(Color color, float multiplier)
    {
        return new Color(
            Mathf.Clamp01(color.r * multiplier),
            Mathf.Clamp01(color.g * multiplier),
            Mathf.Clamp01(color.b * multiplier),
            color.a);
    }

    private void MoveExistingHudBarIntoResourceRoot(string barName)
    {
        if (resourceBarsRoot == null)
        {
            return;
        }

        Transform existing = transform.Find(barName);
        if (existing == null || existing == resourceBarsRoot)
        {
            return;
        }

        existing.SetParent(resourceBarsRoot, false);
    }

    private void MoveExistingBarIntoParent(string barName, Transform parent)
    {
        if (resourceBarsRoot == null || parent == null)
        {
            return;
        }

        Transform existing = resourceBarsRoot.Find(barName);
        if (existing == null || existing.parent == parent)
        {
            return;
        }

        existing.SetParent(parent, false);
    }

    private void EnsureCanvasScaling()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return;
        }

        CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvas.gameObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private static void SetBarFill(RectTransform fill, float current, float max)
    {
        if (fill == null)
        {
            return;
        }

        float normalized = max > 0f ? current / max : 0f;
        fill.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
    }

    private void HideGameOverImmediate()
    {
        if (gameOverPanel == null)
        {
            return;
        }

        gameOverPanel.SetActive(true);

        if (gameOverCanvasGroup == null)
        {
            gameOverCanvasGroup = gameOverPanel.GetComponent<CanvasGroup>();
        }

        if (gameOverCanvasGroup != null)
        {
            gameOverCanvasGroup.alpha = 0f;
            gameOverCanvasGroup.interactable = false;
            gameOverCanvasGroup.blocksRaycasts = false;
        }
    }

    private string BuildHintText()
    {
        if (CanLoadStartMenu())
        {
            return "R - Rise Again    M - Return To Menu    Q - Quit";
        }

        return "R - Rise Again    Q - Quit";
    }

    private bool CanLoadStartMenu()
    {
        return !string.IsNullOrWhiteSpace(startMenuSceneName) && Application.CanStreamedLevelBeLoaded(startMenuSceneName);
    }

    private void RestartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ReturnToStartMenu()
    {
        if (!CanLoadStartMenu())
        {
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(startMenuSceneName);
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static RectTransform GetOrCreateRect(string name, Transform parent, Vector2 size, Vector2 anchoredPosition)
    {
        Transform existing = parent.Find(name);
        GameObject target = existing != null ? existing.gameObject : new GameObject(name);
        if (existing == null)
        {
            target.layer = parent.gameObject.layer;
            target.transform.SetParent(parent, false);
        }

        RectTransform rect = GetOrAdd<RectTransform>(target);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
        rect.localScale = Vector3.one;
        return rect;
    }

    private Text BuildText(string name, Transform parent, string text, int fontSize, FontStyle style, Color color, Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = GetOrCreateRect(name, parent, size, anchoredPosition);
        Text uiText = GetOrAdd<Text>(rect.gameObject);
        uiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiText.fontSize = fontSize;
        uiText.fontStyle = style;
        uiText.alignment = TextAnchor.MiddleCenter;
        uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
        uiText.verticalOverflow = VerticalWrapMode.Overflow;
        uiText.color = color;
        uiText.text = text;

        Shadow shadow = GetOrAdd<Shadow>(rect.gameObject);
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return uiText;
    }

    private Button BuildButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = GetOrCreateRect(name, parent, new Vector2(180f, 52f), Vector2.zero);
        LayoutElement layout = GetOrAdd<LayoutElement>(rect.gameObject);
        layout.preferredWidth = 180f;
        layout.preferredHeight = 52f;

        Image image = GetOrAdd<Image>(rect.gameObject);
        image.color = new Color(0.22f, 0.12f, 0.08f, 0.94f);

        Outline outline = GetOrAdd<Outline>(rect.gameObject);
        outline.effectColor = new Color(0.66f, 0.4f, 0.2f, 0.55f);
        outline.effectDistance = new Vector2(2f, -2f);

        Button button = GetOrAdd<Button>(rect.gameObject);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(onClick);

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        colors.highlightedColor = new Color(1f, 0.86f, 0.72f, 1f);
        colors.pressedColor = new Color(0.8f, 0.68f, 0.56f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        button.colors = colors;

        Text labelText = BuildText("Label", rect, label, 18, FontStyle.Bold, new Color(0.94f, 0.88f, 0.78f, 1f), Vector2.zero, new Vector2(150f, 32f));
        labelText.raycastTarget = false;
        return button;
    }

    private static T GetOrAdd<T>(GameObject gameObject) where T : Component
    {
        T existing = gameObject.GetComponent<T>();
        if (existing != null)
        {
            return existing;
        }

        return gameObject.AddComponent<T>();
    }
}
