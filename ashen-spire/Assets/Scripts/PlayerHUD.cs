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
    public GameObject gameOverPanel;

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

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindObjectOfType<PlayerHealth>();
        }

        EnsureEventSystem();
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
        OnHealthChanged(playerHealth.CurrentHealth, playerHealth.maxHealth);
    }

    private void OnHealthChanged(int currentHealth, int maxHealth)
    {
        if (healthFill == null)
        {
            return;
        }

        float normalized = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
        normalized = Mathf.Clamp01(normalized);
        healthFill.anchorMax = new Vector2(normalized, 1f);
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
