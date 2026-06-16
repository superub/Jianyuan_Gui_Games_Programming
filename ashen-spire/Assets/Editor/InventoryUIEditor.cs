using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(InventoryUI))]
public class InventoryUIEditor : Editor
{
    private const float PreviewMaxHeight = 520f;
    private const float HandleSize = 9f;

    private static readonly Color EquipmentColor = new Color(0.25f, 0.75f, 1f, 0.32f);
    private static readonly Color QuickSlotColor = new Color(1f, 0.72f, 0.22f, 0.36f);
    private static readonly Color SelectedColor = new Color(1f, 0.95f, 0.25f, 0.52f);
    private static readonly Color BorderColor = new Color(0.05f, 0.05f, 0.08f, 0.82f);

    private readonly List<SlotHandle> slotHandles = new List<SlotHandle>();
    private SerializedProperty bag1EquipmentArtwork;
    private SerializedProperty bagArtwork;
    private SerializedProperty quickConsumableSlotRects;
    private int selectedIndex;
    private int activeIndex = -1;
    private int hotControl;
    private bool resizing;
    private Vector2 dragStartMouse;
    private Rect dragStartRect;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawDefaultInspector();
        CacheProperties();

        EditorGUILayout.Space(12f);
        EditorGUILayout.LabelField("Bag1 Slot Region Editor", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Edit mode preview. Drag a colored region to move it. Drag the lower-right square to resize it. Values are normalized to the bag1 artwork.",
            MessageType.Info);

        DrawSlotPicker();
        DrawPreviewEditor();

        serializedObject.ApplyModifiedProperties();
    }

    private void CacheProperties()
    {
        if (bag1EquipmentArtwork == null)
        {
            bag1EquipmentArtwork = serializedObject.FindProperty("bag1EquipmentArtwork");
        }

        if (bagArtwork == null)
        {
            bagArtwork = serializedObject.FindProperty("bagArtwork");
        }

        if (quickConsumableSlotRects == null)
        {
            quickConsumableSlotRects = serializedObject.FindProperty("quickConsumableSlotRects");
        }
    }

    private void BuildSlotHandles()
    {
        slotHandles.Clear();
        AddSlotHandle("Weapon", "weaponSlotRect", EquipmentColor);
        AddSlotHandle("Helmet", "helmetSlotRect", EquipmentColor);
        AddSlotHandle("Ring", "ringSlotRect", EquipmentColor);
        AddSlotHandle("Neck", "necklaceSlotRect", EquipmentColor);
        AddSlotHandle("Armor", "armorSlotRect", EquipmentColor);
        AddSlotHandle("Gloves", "glovesSlotRect", EquipmentColor);
        AddSlotHandle("Talisman", "talismanSlotRect", EquipmentColor);
        AddSlotHandle("Boots", "bootsSlotRect", EquipmentColor);

        if (quickConsumableSlotRects != null)
        {
            quickConsumableSlotRects.arraySize = Mathf.Max(4, quickConsumableSlotRects.arraySize);
            for (int index = 0; index < 4; index++)
            {
                slotHandles.Add(new SlotHandle(
                    $"Quick {index + 1}",
                    quickConsumableSlotRects.GetArrayElementAtIndex(index),
                    QuickSlotColor));
            }
        }
    }

    private void AddSlotHandle(string label, string propertyName, Color color)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            slotHandles.Add(new SlotHandle(label, property, color));
        }
    }

    private void DrawSlotPicker()
    {
        BuildSlotHandles();
        if (slotHandles.Count == 0)
        {
            return;
        }

        string[] labels = new string[slotHandles.Count];
        for (int index = 0; index < slotHandles.Count; index++)
        {
            labels[index] = slotHandles[index].Label;
        }

        selectedIndex = Mathf.Clamp(selectedIndex, 0, slotHandles.Count - 1);
        selectedIndex = EditorGUILayout.Popup("Selected Region", selectedIndex, labels);
    }

    private void DrawPreviewEditor()
    {
        Texture2D texture = GetPreviewTexture();
        if (texture == null)
        {
            EditorGUILayout.HelpBox("Assign bag1EquipmentArtwork or bagArtwork to preview and edit regions.", MessageType.Warning);
            return;
        }

        float inspectorWidth = Mathf.Max(240f, EditorGUIUtility.currentViewWidth - 44f);
        float aspect = texture.height > 0 ? texture.width / (float)texture.height : 1f;
        float previewHeight = Mathf.Min(PreviewMaxHeight, inspectorWidth / Mathf.Max(0.01f, aspect));
        Rect previewRect = GUILayoutUtility.GetRect(inspectorWidth, previewHeight, GUILayout.ExpandWidth(true));

        EditorGUI.DrawPreviewTexture(previewRect, texture, null, ScaleMode.StretchToFill);
        DrawOverlay(previewRect);
        HandlePreviewInput(previewRect);
    }

    private Texture2D GetPreviewTexture()
    {
        CacheProperties();
        Texture2D texture = bag1EquipmentArtwork != null ? bag1EquipmentArtwork.objectReferenceValue as Texture2D : null;
        if (texture != null)
        {
            return texture;
        }

        return bagArtwork != null ? bagArtwork.objectReferenceValue as Texture2D : null;
    }

    private void DrawOverlay(Rect previewRect)
    {
        for (int index = 0; index < slotHandles.Count; index++)
        {
            SlotHandle handle = slotHandles[index];
            Rect screenRect = NormalizedToScreen(previewRect, handle.Property.rectValue);
            Color fillColor = index == selectedIndex ? SelectedColor : handle.Color;

            EditorGUI.DrawRect(screenRect, fillColor);
            DrawBorder(screenRect, BorderColor, 2f);
            EditorGUI.LabelField(new Rect(screenRect.x + 4f, screenRect.y + 3f, screenRect.width - 8f, 18f), handle.Label, EditorStyles.whiteMiniLabel);

            Rect resizeHandle = GetResizeHandleRect(screenRect);
            EditorGUI.DrawRect(resizeHandle, Color.white);
            DrawBorder(resizeHandle, BorderColor, 1f);
        }
    }

    private void HandlePreviewInput(Rect previewRect)
    {
        Event current = Event.current;
        int controlId = GUIUtility.GetControlID(FocusType.Passive);

        switch (current.type)
        {
            case EventType.MouseDown:
                if (current.button != 0 || !previewRect.Contains(current.mousePosition))
                {
                    return;
                }

                int hitIndex = FindHitSlot(previewRect, current.mousePosition, out bool hitResizeHandle);
                if (hitIndex < 0)
                {
                    return;
                }

                selectedIndex = hitIndex;
                activeIndex = hitIndex;
                hotControl = controlId;
                GUIUtility.hotControl = controlId;
                resizing = hitResizeHandle;
                dragStartMouse = current.mousePosition;
                dragStartRect = slotHandles[hitIndex].Property.rectValue;
                current.Use();
                Repaint();
                break;

            case EventType.MouseDrag:
                if (GUIUtility.hotControl != hotControl || activeIndex < 0 || activeIndex >= slotHandles.Count)
                {
                    return;
                }

                Vector2 normalizedDelta = new Vector2(
                    (current.mousePosition.x - dragStartMouse.x) / Mathf.Max(1f, previewRect.width),
                    (current.mousePosition.y - dragStartMouse.y) / Mathf.Max(1f, previewRect.height));
                Rect updatedRect = resizing
                    ? ResizeRect(dragStartRect, normalizedDelta)
                    : MoveRect(dragStartRect, normalizedDelta);

                Undo.RecordObject(target, "Edit Inventory UI Region");
                slotHandles[activeIndex].Property.rectValue = updatedRect;
                serializedObject.ApplyModifiedProperties();
                current.Use();
                Repaint();
                break;

            case EventType.MouseUp:
                if (GUIUtility.hotControl != hotControl)
                {
                    return;
                }

                GUIUtility.hotControl = 0;
                activeIndex = -1;
                hotControl = 0;
                current.Use();
                break;
        }
    }

    private int FindHitSlot(Rect previewRect, Vector2 mousePosition, out bool hitResizeHandle)
    {
        hitResizeHandle = false;
        for (int index = slotHandles.Count - 1; index >= 0; index--)
        {
            Rect screenRect = NormalizedToScreen(previewRect, slotHandles[index].Property.rectValue);
            if (GetResizeHandleRect(screenRect).Contains(mousePosition))
            {
                hitResizeHandle = true;
                return index;
            }

            if (screenRect.Contains(mousePosition))
            {
                return index;
            }
        }

        return -1;
    }

    private static Rect MoveRect(Rect rect, Vector2 delta)
    {
        rect.x = Mathf.Clamp01(rect.x + delta.x);
        rect.y = Mathf.Clamp01(rect.y + delta.y);
        rect.x = Mathf.Min(rect.x, 1f - rect.width);
        rect.y = Mathf.Min(rect.y, 1f - rect.height);
        return ClampRect(rect);
    }

    private static Rect ResizeRect(Rect rect, Vector2 delta)
    {
        rect.width = Mathf.Clamp(rect.width + delta.x, 0.02f, 1f - rect.x);
        rect.height = Mathf.Clamp(rect.height + delta.y, 0.02f, 1f - rect.y);
        return ClampRect(rect);
    }

    private static Rect ClampRect(Rect rect)
    {
        rect.width = Mathf.Clamp(rect.width, 0.02f, 1f);
        rect.height = Mathf.Clamp(rect.height, 0.02f, 1f);
        rect.x = Mathf.Clamp(rect.x, 0f, 1f - rect.width);
        rect.y = Mathf.Clamp(rect.y, 0f, 1f - rect.height);
        return rect;
    }

    private static Rect NormalizedToScreen(Rect parent, Rect normalizedRect)
    {
        return new Rect(
            parent.x + parent.width * normalizedRect.x,
            parent.y + parent.height * normalizedRect.y,
            parent.width * normalizedRect.width,
            parent.height * normalizedRect.height);
    }

    private static Rect GetResizeHandleRect(Rect rect)
    {
        return new Rect(rect.xMax - HandleSize, rect.yMax - HandleSize, HandleSize, HandleSize);
    }

    private static void DrawBorder(Rect rect, Color color, float thickness)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    private readonly struct SlotHandle
    {
        public SlotHandle(string label, SerializedProperty property, Color color)
        {
            Label = label;
            Property = property;
            Color = color;
        }

        public string Label { get; }
        public SerializedProperty Property { get; }
        public Color Color { get; }
    }
}
