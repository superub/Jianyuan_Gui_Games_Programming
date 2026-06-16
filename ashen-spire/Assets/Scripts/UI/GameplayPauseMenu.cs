using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public class GameplayPauseMenu : MonoBehaviour
{
    [Header("Input")]
    public KeyCode toggleKey = KeyCode.Escape;

    [Header("Scene")]
    public string startMenuSceneName = "StartMenu";

    [Header("Layout")]
    public Rect menuRect = new Rect(0f, 0f, 1120f, 720f);

    private static GameplayPauseMenu openMenu;
    private bool isOpen;
    private float previousTimeScale = 1f;

    public static bool IsAnyOpen => openMenu != null && openMenu.isOpen;

    public static GameplayPauseMenu GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        GameplayPauseMenu menu = owner.GetComponent<GameplayPauseMenu>();
        if (menu == null)
        {
            menu = owner.AddComponent<GameplayPauseMenu>();
        }

        return menu;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(toggleKey))
        {
            return;
        }

        if (UiInputBlocker.WasEscapeConsumedThisFrame)
        {
            return;
        }

        if (DeveloperModifier.IsAnyOpen || InventoryUI.IsAnyOpen || GoddessStatue.HasOpenPanel)
        {
            UiInputBlocker.ConsumeEscapeThisFrame();
            return;
        }

        if (isOpen)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }

        float panelWidth = Mathf.Min(menuRect.width, Screen.width * 0.92f);
        float panelHeight = Mathf.Min(menuRect.height, Screen.height * 0.88f);
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f + menuRect.x,
            (Screen.height - panelHeight) * 0.5f + menuRect.y,
            panelWidth,
            panelHeight);

        GothicMenuGui.DrawDimBackdrop();
        GothicMenuGui.DrawPanel(panel);
        GothicMenuGui.DrawTitle(new Rect(panel.x + 48f, panel.y + 30f, panel.width - 96f, 44f), "SETTINGS");
        GothicMenuGui.DrawSubtitle(new Rect(panel.x + 48f, panel.y + 78f, panel.width - 96f, 28f), "Game paused / Controls guide");

        Rect guidePanel = new Rect(panel.x + 58f, panel.y + 132f, panel.width * 0.61f, panel.height - 198f);
        DrawGuideBox(guidePanel);

        float buttonWidth = Mathf.Min(300f, panel.width * 0.26f);
        float buttonHeight = 58f;
        float buttonX = panel.xMax - buttonWidth - 68f;
        float buttonY = panel.y + 178f;

        if (GothicMenuGui.Button(new Rect(buttonX, buttonY, buttonWidth, buttonHeight), "RESUME"))
        {
            CloseMenu();
        }

        if (GothicMenuGui.Button(new Rect(buttonX, buttonY + 84f, buttonWidth, buttonHeight), "RETURN TO MAIN MENU"))
        {
            ReturnToMainMenu();
        }

        if (GothicMenuGui.Button(new Rect(buttonX, buttonY + 168f, buttonWidth, buttonHeight), "QUIT GAME"))
        {
            QuitGame();
        }

        GothicMenuGui.DrawSubtitle(new Rect(panel.x + 36f, panel.yMax - 44f, panel.width - 72f, 28f), $"Press {toggleKey} to close");
    }

    private void DrawGuideBox(Rect rect)
    {
        DrawTintRect(rect, new Color(0.03f, 0.025f, 0.045f, 0.78f));
        DrawFrame(rect, new Color(0.62f, 0.22f, 0.78f, 0.7f), 2f);

        GothicMenuGui.DrawSubtitle(new Rect(rect.x + 22f, rect.y + 16f, rect.width - 44f, 30f), "Controls / Skill Keys");

        float columnGap = 18f;
        float columnTop = rect.y + 62f;
        float columnWidth = (rect.width - 56f - columnGap) * 0.5f;
        Rect leftColumn = new Rect(rect.x + 28f, columnTop, columnWidth, rect.height - 86f);
        Rect rightColumn = new Rect(leftColumn.xMax + columnGap, columnTop, columnWidth, leftColumn.height);

        string basicControls =
            "Basic Controls\n" +
            "A / D: Move left / right\n" +
            "Space: Jump / Double jump\n" +
            "Wall contact + Space: Wall jump\n" +
            "Left Shift / K: Dash\n" +
            "E: Interact\n" +
            "B: Open inventory\n" +
            "Q: Open quest log\n" +
            "1 / 2 / 3 / 4: Use quick consumables";

        string combatControls =
            "Combat Skills\n" +
            "J / Left Mouse: Normal attack / Combo\n" +
            "L / Right Mouse: Guard / Parry\n" +
            "Hold U, then release: Charged attack\n" +
            "I: Sword wave\n" +
            "F: Enchant weapon, costs mana and lasts 5 seconds\n" +
            "O: Ultimate\n" +
            "Statue: Save, recover, and refresh enemies and resources";

        DrawGuideColumn(leftColumn, basicControls);
        DrawGuideColumn(rightColumn, combatControls);
    }

    private static void DrawGuideColumn(Rect rect, string text)
    {
        DrawTintRect(rect, new Color(0.08f, 0.055f, 0.12f, 0.54f));
        DrawFrame(rect, new Color(0.56f, 0.18f, 0.76f, 0.48f), 1f);
        GothicMenuGui.DrawBody(new Rect(rect.x + 18f, rect.y + 16f, rect.width - 36f, rect.height - 32f), text);
    }

    public void OpenMenu()
    {
        if (isOpen)
        {
            return;
        }

        if (openMenu != null && openMenu != this)
        {
            openMenu.CloseMenu();
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        isOpen = true;
        openMenu = this;
    }

    public void CloseMenu()
    {
        if (!isOpen)
        {
            return;
        }

        Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        isOpen = false;

        if (openMenu == this)
        {
            openMenu = null;
        }
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrWhiteSpace(startMenuSceneName) && Application.CanStreamedLevelBeLoaded(startMenuSceneName))
        {
            SceneManager.LoadScene(startMenuSceneName);
        }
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

    private static void DrawFrame(Rect rect, Color color, float thickness)
    {
        DrawTintRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color);
        DrawTintRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color);
        DrawTintRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color);
        DrawTintRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color);
    }

    private static void DrawTintRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void OnDisable()
    {
        if (openMenu == this)
        {
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
            openMenu = null;
        }

        isOpen = false;
    }
}
