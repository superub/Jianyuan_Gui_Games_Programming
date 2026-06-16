using System;
using UnityEngine;

public class CgCutscenePlayer : MonoBehaviour
{
    private const float MinInputDelay = 0.18f;

    private static CgCutscenePlayer activePlayer;

    private Texture2D image;
    private string title;
    private string subtitle;
    private string[] pages;
    private Action onComplete;
    private bool pauseGame;
    private float previousTimeScale = 1f;
    private float startedAtRealtime;
    private int pageIndex;

    private GUIStyle bodyStyle;
    private GUIStyle hintStyle;
    private GUIStyle pageStyle;

    public static bool IsPlaying => activePlayer != null;

    public static void Play(Texture2D image, string title, string subtitle, string[] pages, Action onComplete = null, bool pauseGame = true)
    {
        if (image == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (activePlayer != null)
        {
            activePlayer.Finish();
        }

        GameObject playerObject = new GameObject("CgCutscenePlayer");
        DontDestroyOnLoad(playerObject);

        activePlayer = playerObject.AddComponent<CgCutscenePlayer>();
        activePlayer.Begin(image, title, subtitle, pages, onComplete, pauseGame);
    }

    private void Begin(Texture2D cutsceneImage, string cutsceneTitle, string cutsceneSubtitle, string[] cutscenePages, Action completeCallback, bool shouldPauseGame)
    {
        image = cutsceneImage;
        title = cutsceneTitle;
        subtitle = cutsceneSubtitle;
        pages = cutscenePages != null && cutscenePages.Length > 0 ? cutscenePages : new[] { string.Empty };
        onComplete = completeCallback;
        pauseGame = shouldPauseGame;
        startedAtRealtime = Time.realtimeSinceStartup;
        pageIndex = 0;

        if (pauseGame)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    private void Update()
    {
        if (!CanAdvance())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.E))
        {
            Advance();
        }
    }

    private void OnGUI()
    {
        if (image == null)
        {
            return;
        }

        EnsureStyles();
        DrawBackdrop();
        DrawCgImage();
        DrawTextPanel();
        HandleMouseInput();
    }

    private void DrawBackdrop()
    {
        Color previousColor = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void DrawCgImage()
    {
        float maxWidth = Screen.width;
        float maxHeight = Screen.height;
        float imageAspect = image.width / (float)Mathf.Max(1, image.height);
        float screenAspect = maxWidth / Mathf.Max(1f, maxHeight);

        float width;
        float height;
        if (screenAspect > imageAspect)
        {
            height = maxHeight;
            width = height * imageAspect;
        }
        else
        {
            width = maxWidth;
            height = width / imageAspect;
        }

        Rect imageRect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit, true);

        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.34f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void DrawTextPanel()
    {
        float panelWidth = Mathf.Min(Screen.width * 0.84f, 1180f);
        float panelHeight = Mathf.Clamp(Screen.height * 0.28f, 230f, 320f);
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            Screen.height - panelHeight - Mathf.Max(24f, Screen.height * 0.035f),
            panelWidth,
            panelHeight);

        GothicMenuGui.DrawPanel(panel);
        GothicMenuGui.DrawTitle(new Rect(panel.x + 42f, panel.y + 22f, panel.width - 84f, 36f), title);
        GothicMenuGui.DrawSubtitle(new Rect(panel.x + 42f, panel.y + 68f, panel.width - 84f, 24f), subtitle);

        Rect bodyRect = new Rect(panel.x + 58f, panel.y + 108f, panel.width - 116f, panel.height - 164f);
        GUI.Label(bodyRect, pages[Mathf.Clamp(pageIndex, 0, pages.Length - 1)], bodyStyle);

        Rect pageRect = new Rect(panel.x + 58f, panel.yMax - 46f, 160f, 24f);
        GUI.Label(pageRect, $"{pageIndex + 1}/{pages.Length}", pageStyle);

        float pulse = 0.65f + Mathf.Sin(Time.realtimeSinceStartup * 5f) * 0.35f;
        Color previousContentColor = GUI.contentColor;
        GUI.contentColor = new Color(0.95f, 0.82f, 1f, 0.72f + pulse * 0.22f);
        GUI.Label(new Rect(panel.xMax - 360f, panel.yMax - 52f, 300f, 30f), "Space / Enter / E / Click to Continue", hintStyle);
        GUI.contentColor = previousContentColor;
    }

    private void HandleMouseInput()
    {
        Event current = Event.current;
        if (current.type != EventType.MouseDown || current.button != 0 || !CanAdvance())
        {
            return;
        }

        current.Use();
        Advance();
    }

    private bool CanAdvance()
    {
        return Time.realtimeSinceStartup - startedAtRealtime >= MinInputDelay;
    }

    private void Advance()
    {
        if (pageIndex < pages.Length - 1)
        {
            pageIndex++;
            startedAtRealtime = Time.realtimeSinceStartup;
            return;
        }

        Finish();
    }

    private void Finish()
    {
        if (pauseGame)
        {
            Time.timeScale = previousTimeScale;
        }

        Action callback = onComplete;
        onComplete = null;

        if (activePlayer == this)
        {
            activePlayer = null;
        }

        callback?.Invoke();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (activePlayer == this)
        {
            if (pauseGame)
            {
                Time.timeScale = previousTimeScale;
            }

            activePlayer = null;
        }
    }

    private void EnsureStyles()
    {
        if (bodyStyle != null)
        {
            return;
        }

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * 0.025f, 22f, 30f)),
            fontStyle = FontStyle.Normal,
            wordWrap = true,
            richText = true
        };
        bodyStyle.normal.textColor = new Color(0.96f, 0.92f, 1f, 1f);

        hintStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * 0.018f, 16f, 22f)),
            fontStyle = FontStyle.Bold
        };
        hintStyle.normal.textColor = new Color(0.9f, 0.72f, 1f, 1f);

        pageStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * 0.017f, 15f, 20f)),
            fontStyle = FontStyle.Bold
        };
        pageStyle.normal.textColor = new Color(0.74f, 0.62f, 0.86f, 1f);
    }
}
