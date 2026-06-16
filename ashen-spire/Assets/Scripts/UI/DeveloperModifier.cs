using System;
using UnityEngine;

[DisallowMultipleComponent]
public class DeveloperModifier : MonoBehaviour
{
    [Header("Input")]
    public KeyCode toggleKey = KeyCode.F10;
    public KeyCode closeKey = KeyCode.Escape;

    [Header("Currency")]
    public int smallAshGrant = 100;
    public int mediumAshGrant = 1000;
    public int largeAshGrant = 10000;
    public int setAshAmount = 99999;

    [Header("Layout")]
    public Rect panelRect = new Rect(0f, 0f, 980f, 680f);

    private static DeveloperModifier openModifier;
    private PlayerProgression progression;
    private PlayerHealth playerHealth;
    private Vector2 skillScroll;
    private bool isOpen;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;

    public static bool IsAnyOpen => openModifier != null && openModifier.isOpen;

    public static DeveloperModifier GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        DeveloperModifier modifier = owner.GetComponent<DeveloperModifier>();
        if (modifier == null)
        {
            modifier = owner.AddComponent<DeveloperModifier>();
        }

        return modifier;
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void Update()
    {
        ResolveReferences();

        if (isOpen && Input.GetKeyDown(closeKey))
        {
            UiInputBlocker.ConsumeEscapeThisFrame();
            Close();
            return;
        }

        if (!Input.GetKeyDown(toggleKey))
        {
            return;
        }

        if (isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }

        EnsureStyles();
        ResolveReferences();

        float panelWidth = Mathf.Min(panelRect.width, Screen.width * 0.9f);
        float panelHeight = Mathf.Min(panelRect.height, Screen.height * 0.88f);
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f + panelRect.x,
            (Screen.height - panelHeight) * 0.5f + panelRect.y,
            panelWidth,
            panelHeight);

        DrawTintRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.015f, 0.025f, 0.58f));
        DrawPanel(panel);

        GUI.Label(new Rect(panel.x + 38f, panel.y + 24f, panel.width - 76f, 34f), "DEVELOPER MODIFIER", titleStyle);
        GUI.Label(new Rect(panel.x + 38f, panel.y + 60f, panel.width - 76f, 24f), $"Press {toggleKey} to toggle. Changes are real game data and will be saved if you save.", subtitleStyle);

        if (progression == null)
        {
            GUI.Label(new Rect(panel.x + 40f, panel.y + 112f, panel.width - 80f, 32f), "PlayerProgression not found.", bodyStyle);
            return;
        }

        DrawCurrencyTools(panel);
        DrawSkillTools(panel);
        DrawPlayerTools(panel);

        GUI.Label(new Rect(panel.x + 38f, panel.yMax - 36f, panel.width - 76f, 22f), $"Ash Essence: {progression.AshEssence}     Esc closes this panel", subtitleStyle);
    }

    private void DrawCurrencyTools(Rect panel)
    {
        Rect area = new Rect(panel.x + 42f, panel.y + 112f, panel.width * 0.38f, 230f);
        DrawSection(area, "Currency");

        GUI.Label(new Rect(area.x + 20f, area.y + 48f, area.width - 40f, 28f), $"Current Ash Essence: {progression.AshEssence}", bodyStyle);

        float buttonY = area.y + 88f;
        if (GUI.Button(new Rect(area.x + 20f, buttonY, area.width - 40f, 36f), $"+{smallAshGrant} Ash", buttonStyle))
        {
            progression.AddAshEssence(smallAshGrant);
        }

        if (GUI.Button(new Rect(area.x + 20f, buttonY + 46f, area.width - 40f, 36f), $"+{mediumAshGrant} Ash", buttonStyle))
        {
            progression.AddAshEssence(mediumAshGrant);
        }

        if (GUI.Button(new Rect(area.x + 20f, buttonY + 92f, area.width - 40f, 36f), $"+{largeAshGrant} Ash", buttonStyle))
        {
            progression.AddAshEssence(largeAshGrant);
        }

        if (GUI.Button(new Rect(area.x + 20f, buttonY + 138f, area.width - 40f, 36f), $"Set Ash To {setAshAmount}", buttonStyle))
        {
            progression.DeveloperSetAshEssence(setAshAmount);
        }
    }

    private void DrawSkillTools(Rect panel)
    {
        Rect area = new Rect(panel.x + panel.width * 0.45f, panel.y + 112f, panel.width * 0.5f - 42f, panel.height - 182f);
        DrawSection(area, "Skills");

        if (GUI.Button(new Rect(area.x + 20f, area.y + 48f, area.width - 40f, 38f), "Unlock All Skills", buttonStyle))
        {
            progression.DeveloperUnlockAllSkills();
        }

        Rect viewRect = new Rect(area.x + 20f, area.y + 100f, area.width - 40f, area.height - 122f);
        int skillCount = Enum.GetValues(typeof(PlayerProgression.SkillType)).Length;
        Rect contentRect = new Rect(0f, 0f, viewRect.width - 18f, skillCount * 74f + 8f);
        skillScroll = GUI.BeginScrollView(viewRect, skillScroll, contentRect, false, true);

        int index = 0;
        foreach (PlayerProgression.SkillType skill in Enum.GetValues(typeof(PlayerProgression.SkillType)))
        {
            DrawSkillRow(new Rect(0f, index * 74f, contentRect.width - 6f, 66f), skill);
            index++;
        }

        GUI.EndScrollView();
    }

    private void DrawSkillRow(Rect row, PlayerProgression.SkillType skill)
    {
        DrawTintRect(row, new Color(0.075f, 0.055f, 0.115f, 0.68f));
        DrawFrame(row, new Color(0.55f, 0.22f, 0.72f, 0.52f), 1f);

        bool unlocked = progression.HasSkill(skill);
        string name = progression.GetSkillName(skill);
        GUI.Label(new Rect(row.x + 12f, row.y + 8f, row.width * 0.46f, 22f), unlocked ? $"{name}  [Unlocked]" : name, bodyStyle);
        GUI.Label(new Rect(row.x + 12f, row.y + 32f, row.width * 0.64f, 24f), progression.GetSkillDescription(skill), smallStyle);

        bool previousEnabled = GUI.enabled;
        GUI.enabled = !unlocked;
        if (GUI.Button(new Rect(row.xMax - 150f, row.y + 16f, 132f, 34f), "Unlock", buttonStyle))
        {
            progression.DeveloperUnlockSkill(skill);
        }

        GUI.enabled = previousEnabled;
    }

    private void DrawPlayerTools(Rect panel)
    {
        Rect area = new Rect(panel.x + 42f, panel.y + 362f, panel.width * 0.38f, 154f);
        DrawSection(area, "Player");

        if (GUI.Button(new Rect(area.x + 20f, area.y + 52f, area.width - 40f, 36f), "Restore Health / Mana / Stamina", buttonStyle))
        {
            playerHealth?.RestoreToFull();
            PlayerResources.GetOrAdd(gameObject)?.RestoreAll();
        }

        GUI.Label(new Rect(area.x + 20f, area.y + 100f, area.width - 40f, 36f), "Tip: use the statue to save these changes into a save slot.", smallStyle);
    }

    private void Open()
    {
        if (openModifier != null && openModifier != this)
        {
            openModifier.Close();
        }

        isOpen = true;
        openModifier = this;
    }

    private void Close()
    {
        isOpen = false;
        if (openModifier == this)
        {
            openModifier = null;
        }
    }

    private void ResolveReferences()
    {
        if (progression == null)
        {
            progression = PlayerProgression.GetOrAdd(gameObject);
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }

        Color textColor = new Color(0.95f, 0.91f, 1f, 1f);
        Color mutedColor = new Color(0.73f, 0.66f, 0.86f, 1f);

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            normal = { textColor = mutedColor }
        };

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        smallStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            wordWrap = true,
            normal = { textColor = mutedColor }
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };
    }

    private static void DrawPanel(Rect rect)
    {
        DrawTintRect(rect, new Color(0.02f, 0.015f, 0.028f, 0.98f));
        DrawTintRect(new Rect(rect.x + 10f, rect.y + 10f, rect.width - 20f, rect.height - 20f), new Color(0.075f, 0.055f, 0.11f, 0.88f));
        DrawFrame(rect, new Color(0.92f, 0.2f, 1f, 0.92f), 3f);
        DrawFrame(new Rect(rect.x + 12f, rect.y + 12f, rect.width - 24f, rect.height - 24f), new Color(0.45f, 0.14f, 0.66f, 0.82f), 2f);
    }

    private void DrawSection(Rect rect, string title)
    {
        DrawTintRect(rect, new Color(0.035f, 0.026f, 0.052f, 0.86f));
        DrawFrame(rect, new Color(0.62f, 0.22f, 0.82f, 0.68f), 2f);
        GUI.Label(new Rect(rect.x + 18f, rect.y + 12f, rect.width - 36f, 24f), title, titleStyle);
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
}
