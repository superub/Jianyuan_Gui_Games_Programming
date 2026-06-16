using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class StartMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "MainWorld";
    [SerializeField] private Texture2D openingCg;
    [SerializeField] private bool playOpeningCgForNewGame = true;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private bool useBakedMainUiButtons = true;
    [SerializeField] private bool showBakedButtonHoverEffects = true;
    [SerializeField] private bool showBakedButtonDebugBounds;
    [SerializeField] private bool showBakedButtonSceneBounds;
    [SerializeField] private RectTransform bakedMainUiRect;
    [SerializeField] private float bakedButtonCenterX = 0.5f;
    [SerializeField] private float bakedButtonWidth = 0.18f;
    [SerializeField] private float bakedButtonHeight = 0.052f;
    [SerializeField] private float startButtonYFromTop = 0.59f;
    [SerializeField] private float continueButtonYFromTop = 0.68f;
    [SerializeField] private float settingsButtonYFromTop = 0.77f;
    [SerializeField] private float exitButtonYFromTop = 0.86f;
    [SerializeField] private bool showSaveSlots = false;
    [SerializeField] private Rect saveSlotPanelRect = new Rect(0f, 0f, 580f, 360f);
    [SerializeField] private Rect settingsPanelRect = new Rect(0f, 0f, 620f, 390f);

    private const float BakedUiAspect = 16f / 9f;
    private static readonly string[] OpeningCgPages =
    {
        "You awaken between ash and bells. The village has not been destroyed, but something old and patient keeps it pinned in place.",
        "The sister guards the last flame, the blacksmith guards broken blades, and the merchant guards rumors he refuses to finish. Everyone is waiting for someone who can walk beyond the mist.",
        "Go left to clear monsters, go right to find ore veins, and rest at the statue to save, recover, and strengthen yourself with ash. Then face the Ashen Knight."
    };

    private bool settingsPanelOpen;

    public void StartGame()
    {
        StartNewGame();
    }

    public void StartNewGame()
    {
        GameSaveSystem.BeginNewGame();

        if (playOpeningCgForNewGame && openingCg != null)
        {
            CgCutscenePlayer.Play(
                openingCg,
                "Awakening of Ashen Village",
                "Act I: The Village That Still Burns",
                OpeningCgPages,
                LoadGameplayScene,
                false);
            return;
        }

        LoadGameplayScene();
    }

    private void LoadGameplayScene()
    {
        if (!string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    public void StartNewGameInSlot(int saveSlot)
    {
        StartNewGame();
    }

    public void ContinueGame()
    {
        settingsPanelOpen = false;
        showSaveSlots = true;
    }

    public void ContinueGameFromSlot(int saveSlot)
    {
        if (!GameSaveSystem.HasSaveInSlot(saveSlot))
        {
            return;
        }

        GameSaveSystem.LoadSavedGameOrScene(gameplaySceneName, saveSlot);
    }

    public void StartNewGameSlot1()
    {
        StartNewGame();
    }

    public void StartNewGameSlot2()
    {
        StartNewGame();
    }

    public void StartNewGameSlot3()
    {
        StartNewGame();
    }

    public void ContinueGameSlot1()
    {
        ContinueGameFromSlot(1);
    }

    public void ContinueGameSlot2()
    {
        ContinueGameFromSlot(2);
    }

    public void ContinueGameSlot3()
    {
        ContinueGameFromSlot(3);
    }

    private void Update()
    {
        if (CgCutscenePlayer.IsPlaying)
        {
            return;
        }

        if ((settingsPanelOpen || showSaveSlots) && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseHowToPlay();
            showSaveSlots = false;
        }
    }

    private void OnGUI()
    {
        if (CgCutscenePlayer.IsPlaying)
        {
            return;
        }

        if (useBakedMainUiButtons)
        {
            DrawBakedMainUiButtons();
        }

        if (settingsPanelOpen)
        {
            DrawSettingsPanel();
        }

        if (showSaveSlots)
        {
            DrawSaveSlotPanel();
            return;
        }
    }

    private void DrawBakedMainUiButtons()
    {
        if (settingsPanelOpen || showSaveSlots || (howToPlayPanel != null && howToPlayPanel.activeSelf))
        {
            return;
        }

        Rect imageRect = GetBakedUiScreenRect();
        Rect startRect = GetBakedButtonRect(imageRect, startButtonYFromTop);
        Rect continueRect = GetBakedButtonRect(imageRect, continueButtonYFromTop);
        Rect settingsRect = GetBakedButtonRect(imageRect, settingsButtonYFromTop);
        Rect exitRect = GetBakedButtonRect(imageRect, exitButtonYFromTop);

        DrawBakedButtonHoverEffect(startRect);
        DrawBakedButtonHoverEffect(continueRect);
        DrawBakedButtonHoverEffect(settingsRect);
        DrawBakedButtonHoverEffect(exitRect);

        if (GUI.Button(startRect, GUIContent.none, GUIStyle.none))
        {
            StartGame();
        }

        if (GUI.Button(continueRect, GUIContent.none, GUIStyle.none))
        {
            ContinueGame();
        }

        if (GUI.Button(settingsRect, GUIContent.none, GUIStyle.none))
        {
            ToggleHowToPlay();
        }

        if (GUI.Button(exitRect, GUIContent.none, GUIStyle.none))
        {
            QuitGame();
        }

        if (showBakedButtonDebugBounds)
        {
            DrawDebugRect(startRect, "START");
            DrawDebugRect(continueRect, "CONTINUE");
            DrawDebugRect(settingsRect, "SETTINGS");
            DrawDebugRect(exitRect, "EXIT");
        }
    }

    private void DrawBakedButtonHoverEffect(Rect rect)
    {
        if (!showBakedButtonHoverEffects || Event.current.type != EventType.Repaint || !rect.Contains(Event.current.mousePosition))
        {
            return;
        }

        float pulse = 0.5f + Mathf.Sin(Time.realtimeSinceStartup * 7.5f) * 0.5f;
        Rect outerGlow = Expand(rect, 12f + pulse * 4f);
        Rect middleGlow = Expand(rect, 6f);
        Color previousColor = GUI.color;

        DrawGuiRect(outerGlow, new Color(0.9f, 0.12f, 1f, 0.08f + pulse * 0.04f));
        DrawGuiRect(middleGlow, new Color(0.9f, 0.12f, 1f, 0.12f));
        DrawGuiFrame(Expand(rect, 4f), new Color(1f, 0.28f, 1f, 0.65f + pulse * 0.25f), 2f);
        DrawGuiFrame(rect, new Color(1f, 0.74f, 1f, 0.8f), 1.5f);

        float lineInset = rect.width * 0.12f;
        DrawGuiRect(new Rect(rect.xMin + lineInset, rect.yMin + 5f, rect.width - lineInset * 2f, 2f), new Color(1f, 0.5f, 1f, 0.82f));
        DrawGuiRect(new Rect(rect.xMin + lineInset, rect.yMax - 7f, rect.width - lineInset * 2f, 2f), new Color(0.7f, 0.12f, 1f, 0.72f));

        float gemSize = Mathf.Min(14f, rect.height * 0.32f);
        DrawGuiRect(new Rect(rect.xMin - gemSize * 0.45f, rect.center.y - gemSize * 0.5f, gemSize, gemSize), new Color(1f, 0.18f, 1f, 0.9f));
        DrawGuiRect(new Rect(rect.xMax - gemSize * 0.55f, rect.center.y - gemSize * 0.5f, gemSize, gemSize), new Color(1f, 0.18f, 1f, 0.9f));

        GUI.color = previousColor;
    }

    private void DrawSaveSlotPanel()
    {
        Rect panel = new Rect(
            (Screen.width - saveSlotPanelRect.width) * 0.5f + saveSlotPanelRect.x,
            (Screen.height - saveSlotPanelRect.height) * 0.5f + saveSlotPanelRect.y,
            saveSlotPanelRect.width,
            saveSlotPanelRect.height);

        GothicMenuGui.DrawDimBackdrop();
        GothicMenuGui.DrawPanel(panel);
        GothicMenuGui.DrawTitle(new Rect(panel.x + 36f, panel.y + 22f, panel.width - 72f, 34f), "LOAD SAVE");
        GothicMenuGui.DrawSubtitle(new Rect(panel.x + 36f, panel.y + 66f, panel.width - 72f, 22f), "Choose one of the saved records");

        float rowX = panel.x + 46f;
        float rowY = panel.y + 106f;
        float rowWidth = panel.width - 92f;
        for (int slot = 1; slot <= GameSaveSystem.MaxSaveSlots; slot++)
        {
            DrawSaveSlotRow(new Rect(rowX, rowY + (slot - 1) * 58f, rowWidth, 44f), slot);
        }

        if (GothicMenuGui.Button(new Rect(panel.x + 70f, panel.yMax - 62f, panel.width - 140f, 40f), "BACK"))
        {
            showSaveSlots = false;
        }
    }

    private void DrawSettingsPanel()
    {
        Rect panel = new Rect(
            (Screen.width - settingsPanelRect.width) * 0.5f + settingsPanelRect.x,
            (Screen.height - settingsPanelRect.height) * 0.5f + settingsPanelRect.y,
            settingsPanelRect.width,
            settingsPanelRect.height);

        GothicMenuGui.DrawDimBackdrop();
        GothicMenuGui.DrawPanel(panel);
        GothicMenuGui.DrawTitle(new Rect(panel.x + 42f, panel.y + 24f, panel.width - 84f, 34f), "SETTINGS");
        GothicMenuGui.DrawSubtitle(new Rect(panel.x + 42f, panel.y + 70f, panel.width - 84f, 22f), "Controls and basic menu actions");

        string body =
            "Move: A / D\n" +
            "Jump: Space\n" +
            "Attack: J or Left Mouse\n" +
            "Dash: Left Shift or K\n" +
            "Inventory: B\n" +
            "Interact: E\n" +
            "Pause: Esc\n\n" +
            "Tip: Hold toward a wall to slide, then press Space to wall-jump.";

        GothicMenuGui.DrawBody(new Rect(panel.x + 56f, panel.y + 112f, panel.width - 112f, 160f), body);

        float buttonWidth = panel.width - 140f;
        float buttonX = panel.x + 70f;
        float buttonY = panel.yMax - 86f;
        if (GothicMenuGui.Button(new Rect(buttonX, buttonY, buttonWidth, 44f), "CLOSE"))
        {
            CloseHowToPlay();
        }
    }

    private Rect GetBakedUiScreenRect()
    {
        float screenAspect = Screen.width / (float)Screen.height;

        if (screenAspect > BakedUiAspect)
        {
            float width = Screen.height * BakedUiAspect;
            return new Rect((Screen.width - width) * 0.5f, 0f, width, Screen.height);
        }

        float height = Screen.width / BakedUiAspect;
        return new Rect(0f, (Screen.height - height) * 0.5f, Screen.width, height);
    }

    private Rect GetBakedButtonRect(Rect imageRect, float normalizedCenterYFromTop)
    {
        float width = imageRect.width * bakedButtonWidth;
        float height = imageRect.height * bakedButtonHeight;
        float centerX = imageRect.x + imageRect.width * bakedButtonCenterX;
        float centerY = imageRect.y + imageRect.height * normalizedCenterYFromTop;
        return new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
    }

    private static void DrawDebugRect(Rect rect, string label)
    {
        Color previousColor = GUI.color;
        GUI.color = new Color(1f, 0f, 1f, 0.16f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);

        GUI.color = new Color(1f, 0f, 1f, 0.9f);
        GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, rect.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMin, rect.yMax - 2f, rect.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, 2f, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.yMin, 2f, rect.height), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(rect.xMin + 6f, rect.yMin + 4f, rect.width - 12f, 24f), label);
        GUI.color = previousColor;
    }

    private static Rect Expand(Rect rect, float amount)
    {
        return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
    }

    private static void DrawGuiFrame(Rect rect, Color color, float thickness)
    {
        DrawGuiRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color);
        DrawGuiRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color);
        DrawGuiRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color);
        DrawGuiRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color);
    }

    private static void DrawGuiRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void OnDrawGizmos()
    {
        if (!showBakedButtonSceneBounds)
        {
            return;
        }

        RectTransform targetRect = bakedMainUiRect != null ? bakedMainUiRect : FindBakedMainUiRect();
        if (targetRect == null)
        {
            return;
        }

        Rect imageRect = GetBakedUiLocalRect(targetRect.rect);
        DrawSceneRect(targetRect, GetBakedButtonLocalRect(imageRect, startButtonYFromTop), "START");
        DrawSceneRect(targetRect, GetBakedButtonLocalRect(imageRect, continueButtonYFromTop), "CONTINUE");
        DrawSceneRect(targetRect, GetBakedButtonLocalRect(imageRect, settingsButtonYFromTop), "SETTINGS");
        DrawSceneRect(targetRect, GetBakedButtonLocalRect(imageRect, exitButtonYFromTop), "EXIT");
    }

    private RectTransform FindBakedMainUiRect()
    {
        GameObject backdrop = GameObject.Find("Backdrop");
        return backdrop != null ? backdrop.GetComponent<RectTransform>() : null;
    }

    private static Rect GetBakedUiLocalRect(Rect containerRect)
    {
        float containerAspect = containerRect.width / containerRect.height;

        if (containerAspect > BakedUiAspect)
        {
            float width = containerRect.height * BakedUiAspect;
            return new Rect(containerRect.center.x - width * 0.5f, containerRect.yMin, width, containerRect.height);
        }

        float height = containerRect.width / BakedUiAspect;
        return new Rect(containerRect.xMin, containerRect.center.y - height * 0.5f, containerRect.width, height);
    }

    private Rect GetBakedButtonLocalRect(Rect imageRect, float normalizedCenterYFromTop)
    {
        float width = imageRect.width * bakedButtonWidth;
        float height = imageRect.height * bakedButtonHeight;
        float centerX = imageRect.xMin + imageRect.width * bakedButtonCenterX;
        float centerY = imageRect.yMax - imageRect.height * normalizedCenterYFromTop;
        return new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
    }

    private static void DrawSceneRect(RectTransform targetRect, Rect localRect, string label)
    {
        Vector3 bottomLeft = targetRect.TransformPoint(new Vector3(localRect.xMin, localRect.yMin, 0f));
        Vector3 topLeft = targetRect.TransformPoint(new Vector3(localRect.xMin, localRect.yMax, 0f));
        Vector3 topRight = targetRect.TransformPoint(new Vector3(localRect.xMax, localRect.yMax, 0f));
        Vector3 bottomRight = targetRect.TransformPoint(new Vector3(localRect.xMax, localRect.yMin, 0f));

        Gizmos.color = new Color(1f, 0f, 1f, 0.95f);
        Gizmos.DrawLine(bottomLeft, topLeft);
        Gizmos.DrawLine(topLeft, topRight);
        Gizmos.DrawLine(topRight, bottomRight);
        Gizmos.DrawLine(bottomRight, bottomLeft);

#if UNITY_EDITOR
        Handles.color = Color.magenta;
        Handles.Label((topLeft + bottomLeft) * 0.5f, label);
#endif
    }

    private void DrawSaveSlotRow(Rect row, int saveSlot)
    {
        bool hasSave = GameSaveSystem.HasSaveInSlot(saveSlot);
        string summary = GameSaveSystem.GetSaveSlotSummary(saveSlot);
        string label = hasSave ? $"SLOT {saveSlot}  -  {summary}" : $"SLOT {saveSlot}  -  EMPTY";

        bool previousEnabled = GUI.enabled;
        GUI.enabled = hasSave;
        if (GothicMenuGui.Button(row, label))
        {
            ContinueGameFromSlot(saveSlot);
        }

        GUI.enabled = previousEnabled;
    }

    public void ToggleHowToPlay()
    {
        settingsPanelOpen = !settingsPanelOpen;

        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }
    }

    public void CloseHowToPlay()
    {
        settingsPanelOpen = false;

        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
