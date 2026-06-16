#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CharacterAnimationPreviewWindow : EditorWindow
{
    private const string DefaultClipRoot = "Assets/Animations";

    private readonly List<AnimationClip> clips = new List<AnimationClip>();
    private GameObject targetObject;
    private AnimationClip selectedClip;
    private string clipRoot = DefaultClipRoot;
    private string clipSearch = string.Empty;
    private float previewTime;
    private bool previewModeActive;
    private Vector2 scrollPosition;

    [MenuItem("Ashen Spire/Tools/Character Animation Preview")]
    public static void Open()
    {
        CharacterAnimationPreviewWindow window = GetWindow<CharacterAnimationPreviewWindow>("Animation Preview");
        window.minSize = new Vector2(380f, 460f);
        window.RefreshClips();
        window.TryUseSelection();
        window.Show();
    }

    [MenuItem("Ashen Spire/Boss/Fallen Knight Animation Preview")]
    public static void OpenFromLegacyBossMenu()
    {
        Open();
    }

    private void OnEnable()
    {
        RefreshClips();
        TryUseSelection();
    }

    private void OnDisable()
    {
        StopPreviewMode();
    }

    private void OnSelectionChange()
    {
        if (targetObject == null)
        {
            TryUseSelection();
            Repaint();
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Character Animation Preview", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Select a character, enemy, boss, or its SpriteRenderer child, then choose an AnimationClip. This samples the object in Edit Mode so you can inspect scale, pivots, and frame alignment without pressing Play.",
            MessageType.Info);

        using (new EditorGUILayout.HorizontalScope())
        {
            targetObject = (GameObject)EditorGUILayout.ObjectField("Sample Target", targetObject, typeof(GameObject), true);
            if (GUILayout.Button("Use Selection", GUILayout.Width(110f)))
            {
                TryUseSelection();
            }
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            clipRoot = EditorGUILayout.TextField("Clip Root", clipRoot);
            if (GUILayout.Button("Refresh", GUILayout.Width(80f)))
            {
                RefreshClips();
            }
        }

        clipSearch = EditorGUILayout.TextField("Search", clipSearch);

        EditorGUILayout.Space(6f);
        DrawClipButtons();
        EditorGUILayout.Space(6f);
        DrawTimeline();
        EditorGUILayout.Space(6f);
        DrawPreviewControls();
    }

    private void DrawClipButtons()
    {
        EditorGUILayout.LabelField("Clips", EditorStyles.boldLabel);
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(220f));

        int visibleCount = 0;
        foreach (AnimationClip clip in clips)
        {
            if (clip == null || !MatchesSearch(clip))
            {
                continue;
            }

            visibleCount++;
            using (new EditorGUILayout.HorizontalScope())
            {
                bool isSelected = selectedClip == clip;
                GUI.enabled = !isSelected;
                if (GUILayout.Button(clip.name, GUILayout.Height(24f)))
                {
                    SelectClip(clip);
                }
                GUI.enabled = true;

                GUILayout.Label($"{clip.length:0.00}s", GUILayout.Width(46f));
            }
        }

        if (visibleCount == 0)
        {
            EditorGUILayout.HelpBox("No clips found. Check Clip Root or Search.", MessageType.Warning);
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawTimeline()
    {
        selectedClip = (AnimationClip)EditorGUILayout.ObjectField("Current Clip", selectedClip, typeof(AnimationClip), false);
        if (selectedClip == null)
        {
            return;
        }

        float clipLength = Mathf.Max(0.01f, selectedClip.length);
        EditorGUI.BeginChangeCheck();
        previewTime = EditorGUILayout.Slider("Preview Time", previewTime, 0f, clipLength);
        if (EditorGUI.EndChangeCheck())
        {
            SampleCurrentClip();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Start"))
            {
                previewTime = 0f;
                SampleCurrentClip();
            }

            if (GUILayout.Button("Middle"))
            {
                previewTime = clipLength * 0.5f;
                SampleCurrentClip();
            }

            if (GUILayout.Button("End"))
            {
                previewTime = clipLength;
                SampleCurrentClip();
            }
        }
    }

    private void DrawPreviewControls()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Sample Frame", GUILayout.Height(28f)))
            {
                SampleCurrentClip();
            }

            if (GUILayout.Button("Stop Preview", GUILayout.Height(28f)))
            {
                StopPreviewMode();
            }
        }

        if (targetObject == null)
        {
            EditorGUILayout.HelpBox("No target selected. Select a character or its SpriteRenderer child, then click Use Selection.", MessageType.Warning);
        }
    }

    private void SelectClip(AnimationClip clip)
    {
        selectedClip = clip;
        previewTime = 0f;
        SampleCurrentClip();
    }

    private void SampleCurrentClip()
    {
        GameObject sampleTarget = ResolveSampleTarget(targetObject);
        if (sampleTarget == null || selectedClip == null)
        {
            return;
        }

        if (!previewModeActive)
        {
            AnimationMode.StartAnimationMode();
            previewModeActive = true;
        }

        AnimationMode.SampleAnimationClip(sampleTarget, selectedClip, Mathf.Clamp(previewTime, 0f, selectedClip.length));
        SceneView.RepaintAll();
    }

    private void StopPreviewMode()
    {
        if (!previewModeActive)
        {
            return;
        }

        AnimationMode.StopAnimationMode();
        previewModeActive = false;
        SceneView.RepaintAll();
    }

    private void RefreshClips()
    {
        clips.Clear();

        string searchRoot = AssetDatabase.IsValidFolder(clipRoot) ? clipRoot : DefaultClipRoot;
        string[] guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { searchRoot });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null)
            {
                clips.Add(clip);
            }
        }

        clips.Sort((left, right) => string.Compare(left.name, right.name, System.StringComparison.Ordinal));

        if (selectedClip == null && clips.Count > 0)
        {
            selectedClip = clips[0];
        }
    }

    private void TryUseSelection()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            return;
        }

        targetObject = ResolveSampleTarget(selected);
    }

    private bool MatchesSearch(AnimationClip clip)
    {
        return string.IsNullOrWhiteSpace(clipSearch)
            || clip.name.IndexOf(clipSearch, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static GameObject ResolveSampleTarget(GameObject selected)
    {
        if (selected == null)
        {
            return null;
        }

        SpriteRenderer selectedRenderer = selected.GetComponent<SpriteRenderer>();
        if (selectedRenderer != null)
        {
            return selectedRenderer.gameObject;
        }

        SpriteRenderer childRenderer = selected.GetComponentInChildren<SpriteRenderer>();
        if (childRenderer != null)
        {
            return childRenderer.gameObject;
        }

        SpriteRenderer parentRenderer = selected.GetComponentInParent<SpriteRenderer>();
        return parentRenderer != null ? parentRenderer.gameObject : selected;
    }
}
#endif
