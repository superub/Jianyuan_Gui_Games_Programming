using UnityEngine;

public static class GothicMenuGui
{
    private static readonly Color BackdropColor = new Color(0.02f, 0.015f, 0.03f, 0.58f);
    private static readonly Color PanelFillColor = new Color(0.045f, 0.035f, 0.07f, 0.94f);
    private static readonly Color PanelInnerColor = new Color(0.12f, 0.08f, 0.18f, 0.34f);
    private static readonly Color BorderColor = new Color(0.85f, 0.18f, 1f, 0.9f);
    private static readonly Color BorderShadowColor = new Color(0.02f, 0.015f, 0.03f, 0.96f);
    private static readonly Color TextColor = new Color(0.94f, 0.9f, 1f, 1f);
    private static readonly Color MutedTextColor = new Color(0.72f, 0.63f, 0.84f, 1f);

    private static GUIStyle titleStyle;
    private static GUIStyle subtitleStyle;
    private static GUIStyle bodyStyle;
    private static GUIStyle buttonStyle;

    public static void DrawDimBackdrop()
    {
        DrawSolidRect(new Rect(0f, 0f, Screen.width, Screen.height), BackdropColor);
    }

    public static void DrawPanel(Rect rect)
    {
        DrawSolidRect(rect, BorderShadowColor);
        DrawSolidRect(Shrink(rect, 5f), PanelFillColor);
        DrawSolidRect(new Rect(rect.x + 18f, rect.y + 18f, rect.width - 36f, rect.height - 36f), PanelInnerColor);

        DrawFrame(rect, BorderColor, 3f);
        DrawFrame(Shrink(rect, 10f), new Color(0.4f, 0.12f, 0.58f, 0.82f), 2f);

        float gemSize = 14f;
        Rect gem = new Rect(rect.center.x - gemSize * 0.5f, rect.y - 2f, gemSize, gemSize);
        DrawSolidRect(gem, new Color(0.95f, 0.18f, 1f, 0.9f));
    }

    public static void DrawTitle(Rect rect, string text)
    {
        EnsureStyles();
        GUI.Label(rect, text, titleStyle);
        DrawSolidRect(new Rect(rect.x + rect.width * 0.22f, rect.yMax + 6f, rect.width * 0.56f, 2f), BorderColor);
    }

    public static void DrawSubtitle(Rect rect, string text)
    {
        EnsureStyles();
        GUI.Label(rect, text, subtitleStyle);
    }

    public static void DrawBody(Rect rect, string text)
    {
        EnsureStyles();
        GUI.Label(rect, text, bodyStyle);
    }

    public static bool Button(Rect rect, string text)
    {
        EnsureStyles();

        bool enabled = GUI.enabled;
        bool hover = enabled && rect.Contains(Event.current.mousePosition);
        Color fill = enabled
            ? hover ? new Color(0.32f, 0.12f, 0.4f, 0.92f) : new Color(0.13f, 0.09f, 0.18f, 0.9f)
            : new Color(0.07f, 0.06f, 0.09f, 0.72f);
        Color border = enabled
            ? hover ? new Color(1f, 0.28f, 1f, 1f) : new Color(0.62f, 0.22f, 0.78f, 0.9f)
            : new Color(0.26f, 0.18f, 0.32f, 0.72f);

        DrawSolidRect(rect, BorderShadowColor);
        DrawSolidRect(Shrink(rect, 3f), fill);
        DrawFrame(rect, border, 2f);
        DrawSolidRect(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 2f), new Color(1f, 0.4f, 1f, hover ? 0.55f : 0.26f));

        Color previousContentColor = GUI.contentColor;
        GUI.contentColor = enabled ? TextColor : MutedTextColor;
        GUI.Label(rect, text, buttonStyle);
        GUI.contentColor = previousContentColor;

        return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private static void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 34,
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = TextColor;

        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            fontStyle = FontStyle.Italic
        };
        subtitleStyle.normal.textColor = MutedTextColor;

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 19,
            wordWrap = true
        };
        bodyStyle.normal.textColor = TextColor;

        buttonStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 21,
            fontStyle = FontStyle.Bold
        };
        buttonStyle.normal.textColor = TextColor;
    }

    private static Rect Shrink(Rect rect, float amount)
    {
        return new Rect(rect.x + amount, rect.y + amount, rect.width - amount * 2f, rect.height - amount * 2f);
    }

    private static void DrawFrame(Rect rect, Color color, float thickness)
    {
        DrawSolidRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color);
        DrawSolidRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color);
        DrawSolidRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color);
        DrawSolidRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color);
    }

    private static void DrawSolidRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }
}
