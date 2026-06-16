using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class InventoryUI : MonoBehaviour
{
    [Header("Input")]
    public KeyCode toggleKey = KeyCode.B;
    public KeyCode closeKey = KeyCode.Escape;

    [Header("Fallback Layout")]
    public Rect panelRect = new Rect(0f, 0f, 620f, 420f);
    public int visibleRows = 8;

    [Header("Artwork Layout")]
    public bool useBagArtwork = true;
    public Texture2D bag1EquipmentArtwork;
    public Texture2D bag2InventoryArtwork;
    [Tooltip("Old single-background field kept as a fallback for existing scene references.")]
    public Texture2D bagArtwork;
    public int artworkGridColumns = 5;
    public Rect bag2GridRect = new Rect(0.09f, 0.11f, 0.82f, 0.76f);
    public Color fallbackBag2Tint = new Color(0.025f, 0.02f, 0.04f, 0.94f);
    public Color itemGridTint = new Color(0.03f, 0.025f, 0.045f, 0.42f);
    public Color slotTint = new Color(0.08f, 0.065f, 0.12f, 0.62f);
    public Color slotHoverTint = new Color(0.52f, 0.18f, 0.78f, 0.46f);
    public bool showEquipmentSlotRanges = true;
    public Color equipmentSlotRangeTint = new Color(0.25f, 0.7f, 1f, 0.18f);
    public Color equippedSlotTint = new Color(0.9f, 0.72f, 0.2f, 0.25f);
    public Color textColor = new Color(0.88f, 0.84f, 0.96f, 1f);
    public bool showQuestTab = true;

    [Header("Artwork Slot Layout")]
    [Tooltip("All values are normalized to the bag1 artwork rect: x, y, width, height.")]
    public Rect weaponSlotRect = new Rect(0.078f, 0.092f, 0.165f, 0.285f);
    public Rect helmetSlotRect = new Rect(0.395f, 0.083f, 0.165f, 0.145f);
    public Rect ringSlotRect = new Rect(0.575f, 0.132f, 0.112f, 0.098f);
    public Rect necklaceSlotRect = new Rect(0.712f, 0.092f, 0.165f, 0.285f);
    public Rect armorSlotRect = new Rect(0.078f, 0.405f, 0.165f, 0.153f);
    public Rect glovesSlotRect = new Rect(0.078f, 0.590f, 0.165f, 0.153f);
    public Rect talismanSlotRect = new Rect(0.712f, 0.405f, 0.165f, 0.153f);
    public Rect bootsSlotRect = new Rect(0.712f, 0.590f, 0.165f, 0.153f);
    public Rect[] quickConsumableSlotRects =
    {
        new Rect(0.112f, 0.815f, 0.155f, 0.135f),
        new Rect(0.306f, 0.815f, 0.155f, 0.135f),
        new Rect(0.500f, 0.815f, 0.155f, 0.135f),
        new Rect(0.694f, 0.815f, 0.155f, 0.135f)
    };

    [Header("Quick Consumables")]
    public KeyCode[] quickConsumableKeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };
    public Color selectedQuickSlotTint = new Color(0.92f, 0.72f, 0.24f, 0.36f);

    private static InventoryUI openInventory;
    private PlayerInventory inventory;
    private PlayerQuestLog questLog;
    private PlayerHealth playerHealth;
    private PlayerResources playerResources;
    private Vector2 scrollPosition;
    private Vector2 questScrollPosition;
    private bool isOpen;
    private bool showingQuestView;
    private int selectedQuickSlotIndex;
    private float previousTimeScale = 1f;
    private GUIStyle titleStyle;
    private GUIStyle smallLabelStyle;
    private GUIStyle itemNameStyle;
    private GUIStyle quantityStyle;
    private GUIStyle questTitleStyle;
    private GUIStyle questStateStyle;

    public static bool IsAnyOpen => openInventory != null && openInventory.isOpen;

    public static InventoryUI GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        InventoryUI inventoryUi = owner.GetComponent<InventoryUI>();
        if (inventoryUi == null)
        {
            inventoryUi = owner.AddComponent<InventoryUI>();
        }

        return inventoryUi;
    }

    private void Awake()
    {
        inventory = PlayerInventory.GetOrAdd(gameObject);
        questLog = PlayerQuestLog.GetOrAdd(gameObject);
        playerHealth = GetComponent<PlayerHealth>();
        playerResources = PlayerResources.GetOrAdd(gameObject);
        ResolveBagArtwork();
    }

    private void Update()
    {
        if (inventory == null)
        {
            inventory = PlayerInventory.GetOrAdd(gameObject);
        }

        if (questLog == null)
        {
            questLog = PlayerQuestLog.GetOrAdd(gameObject);
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }

        if (playerResources == null)
        {
            playerResources = PlayerResources.GetOrAdd(gameObject);
        }

        HandleQuickConsumableInput();

        if (isOpen && Input.GetKeyDown(closeKey))
        {
            UiInputBlocker.ConsumeEscapeThisFrame();
            CloseInventory();
            return;
        }

        if (!Input.GetKeyDown(toggleKey))
        {
            return;
        }

        if (!isOpen && (DeveloperModifier.IsAnyOpen || GameplayPauseMenu.IsAnyOpen || GoddessStatue.HasOpenPanel))
        {
            return;
        }

        if (isOpen)
        {
            CloseInventory();
        }
        else
        {
            OpenInventory();
        }
    }

    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }

        if (useBagArtwork && (bag1EquipmentArtwork != null || bag2InventoryArtwork != null || bagArtwork != null))
        {
            DrawArtworkInventory();
            return;
        }

        DrawFallbackInventory();
    }

    public void OpenInventory()
    {
        if (isOpen)
        {
            return;
        }

        if (openInventory != null && openInventory != this)
        {
            openInventory.CloseInventory();
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        isOpen = true;
        openInventory = this;
    }

    public void CloseInventory()
    {
        if (!isOpen)
        {
            return;
        }

        Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        isOpen = false;

        if (openInventory == this)
        {
            openInventory = null;
        }
    }

    private void DrawArtworkInventory()
    {
        EnsureStyles();

        Texture2D leftArtwork = bag1EquipmentArtwork != null ? bag1EquipmentArtwork : bagArtwork;
        GetArtworkPanelRects(leftArtwork, bag2InventoryArtwork, out Rect leftPanel, out Rect rightPanel);

        if (leftArtwork != null)
        {
            GUI.DrawTexture(leftPanel, leftArtwork, ScaleMode.StretchToFill, true);
        }

        if (bag2InventoryArtwork != null)
        {
            GUI.DrawTexture(rightPanel, bag2InventoryArtwork, ScaleMode.StretchToFill, true);
        }
        else
        {
            DrawFallbackBag2Panel(rightPanel);
        }

        GUI.Label(ScaleRect(rightPanel, 0.12f, 0.035f, 0.45f, 0.05f), showingQuestView ? "Quests" : "Inventory", titleStyle);
        GUI.Label(ScaleRect(rightPanel, 0.52f, 0.045f, 0.36f, 0.035f), "Click gear to equip / slots to unequip", smallLabelStyle);

        DrawEquipmentArtworkSlots(leftPanel);
        DrawQuickArtworkSlots(leftPanel);
        DrawArtworkModeTabs(rightPanel);
        if (showingQuestView)
        {
            DrawQuestArtworkPanel(rightPanel);
        }
        else
        {
            DrawInventoryArtworkGrid(rightPanel);
        }
        DrawArtworkCloseButton(rightPanel);
    }

    private void DrawFallbackInventory()
    {
        Rect panel = new Rect(
            (Screen.width - panelRect.width) * 0.5f + panelRect.x,
            (Screen.height - panelRect.height) * 0.5f + panelRect.y,
            panelRect.width,
            panelRect.height);

        GUI.Box(panel, string.Empty);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 18f, panel.width - 48f, 26f), showingQuestView ? "Quests" : "Inventory");
        GUI.Label(new Rect(panel.x + 24f, panel.y + 44f, panel.width - 48f, 20f), $"Press {toggleKey} to close");

        DrawFallbackModeTabs(panel);
        if (showingQuestView)
        {
            DrawQuestRows(panel);
        }
        else
        {
            DrawInventoryRows(panel);
        }

        if (GUI.Button(new Rect(panel.x + panel.width - 116f, panel.yMax - 44f, 88f, 28f), "Close"))
        {
            CloseInventory();
        }
    }

    private void DrawInventoryRows(Rect panel)
    {
        Rect listRect = new Rect(panel.x + 24f, panel.y + 112f, panel.width - 48f, panel.height - 174f);
        GUI.Box(listRect, string.Empty);

        if (inventory == null || inventory.Slots.Count == 0)
        {
            GUI.Label(new Rect(listRect.x + 16f, listRect.y + 16f, listRect.width - 32f, 24f), "Backpack is empty.");
            return;
        }

        float rowHeight = 42f;
        float contentHeight = Mathf.Max(listRect.height - 8f, inventory.Slots.Count * rowHeight);
        Rect contentRect = new Rect(0f, 0f, listRect.width - 20f, contentHeight);
        scrollPosition = GUI.BeginScrollView(listRect, scrollPosition, contentRect);

        for (int index = 0; index < inventory.Slots.Count; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            DrawSlotRow(index, slot, rowHeight, contentRect.width);
        }

        GUI.EndScrollView();
    }

    private void DrawSlotRow(int index, InventorySlot slot, float rowHeight, float width)
    {
        if (slot == null || slot.IsEmpty)
        {
            return;
        }

        float top = index * rowHeight + 4f;
        Rect rowRect = new Rect(6f, top, width - 12f, rowHeight - 6f);
        GUI.Box(rowRect, string.Empty);

        string displayName = slot.item != null ? slot.item.displayName : slot.ItemId;
        string itemType = slot.item != null ? slot.item.CategoryLabel : "Unknown";
        string itemDetail = slot.item != null ? slot.item.DetailLabel : string.Empty;
        string quantity = slot.quantity > 1 ? $"x{slot.quantity}" : string.Empty;

        if (slot.item != null && slot.item.icon != null)
        {
            SpriteGuiUtility.DrawSprite(new Rect(rowRect.x + 8f, rowRect.y + 6f, 24f, 24f), slot.item.icon);
        }

        GUI.Label(new Rect(rowRect.x + 42f, rowRect.y + 8f, 240f, 20f), displayName);
        GUI.Label(new Rect(rowRect.x + 290f, rowRect.y + 4f, 120f, 18f), itemType);
        GUI.Label(new Rect(rowRect.x + 290f, rowRect.y + 20f, 160f, 18f), itemDetail);
        if (slot.item != null && slot.item.IsEquipment)
        {
            string equipText = inventory != null && inventory.IsEquipped(slot) ? "Equipped" : "Equip";
            if (GUI.Button(new Rect(rowRect.xMax - 96f, rowRect.y + 5f, 84f, 26f), equipText))
            {
                if (inventory.IsEquipped(slot))
                {
                    inventory.Unequip(slot.item.Slot);
                }
                else
                {
                    inventory.TryEquip(slot);
                }
            }

            return;
        }

        GUI.Label(new Rect(rowRect.xMax - 78f, rowRect.y + 8f, 64f, 20f), quantity);
    }

    private void DrawInventoryArtworkGrid(Rect rightPanel)
    {
        Rect gridRect = ScaleRect(rightPanel, bag2GridRect.x, bag2GridRect.y, bag2GridRect.width, bag2GridRect.height);
        DrawTintRect(gridRect, itemGridTint);

        List<InventorySlot> slots = GetNonEmptySlots();
        if (slots.Count == 0)
        {
            GUI.Label(InnerRect(gridRect, 18f), "Backpack is empty.", smallLabelStyle);
            return;
        }

        int columns = Mathf.Max(1, artworkGridColumns);
        float padding = Mathf.Max(6f, rightPanel.width * 0.012f);
        float cellSize = (gridRect.width - padding * (columns + 1)) / columns;
        float cellPitch = cellSize + padding;
        int rows = Mathf.CeilToInt(slots.Count / (float)columns);
        Rect viewRect = InnerRect(gridRect, padding);
        Rect contentRect = new Rect(0f, 0f, viewRect.width - 18f, Mathf.Max(viewRect.height, rows * cellPitch + padding));

        scrollPosition = GUI.BeginScrollView(viewRect, scrollPosition, contentRect, false, true);

        for (int index = 0; index < slots.Count; index++)
        {
            int row = index / columns;
            int column = index % columns;
            Rect cellRect = new Rect(
                padding + column * cellPitch,
                padding + row * cellPitch,
                cellSize,
                cellSize);

            if (DrawArtworkItemCell(cellRect, slots[index], true, true))
            {
                if (inventory.IsEquipped(slots[index]))
                {
                    inventory.Unequip(slots[index].item.Slot);
                }
                else if (slots[index].item != null && slots[index].item.IsEquipment)
                {
                    inventory.TryEquip(slots[index]);
                }
                else if (slots[index].item != null && slots[index].item.IsConsumable)
                {
                    inventory.AssignQuickSlot(GetClampedSelectedQuickSlotIndex(), slots[index].item);
                }
            }
        }

        GUI.EndScrollView();
    }

    private void DrawArtworkModeTabs(Rect rightPanel)
    {
        if (!showQuestTab)
        {
            showingQuestView = false;
            return;
        }

        Rect itemsButton = ScaleRect(rightPanel, 0.12f, 0.087f, 0.22f, 0.038f);
        Rect questsButton = ScaleRect(rightPanel, 0.36f, 0.087f, 0.22f, 0.038f);
        if (GUI.Button(itemsButton, "Items"))
        {
            showingQuestView = false;
        }

        if (GUI.Button(questsButton, "Quests"))
        {
            showingQuestView = true;
        }
    }

    private void DrawFallbackModeTabs(Rect panel)
    {
        if (!showQuestTab)
        {
            showingQuestView = false;
            return;
        }

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 76f, 100f, 26f), "Items"))
        {
            showingQuestView = false;
        }

        if (GUI.Button(new Rect(panel.x + 132f, panel.y + 76f, 100f, 26f), "Quests"))
        {
            showingQuestView = true;
        }
    }

    private void DrawQuestArtworkPanel(Rect rightPanel)
    {
        Rect questRect = ScaleRect(rightPanel, bag2GridRect.x, bag2GridRect.y, bag2GridRect.width, bag2GridRect.height);
        DrawTintRect(questRect, itemGridTint);
        DrawQuestList(InnerRect(questRect, Mathf.Max(10f, rightPanel.width * 0.018f)));
    }

    private void DrawQuestRows(Rect panel)
    {
        Rect listRect = new Rect(panel.x + 24f, panel.y + 112f, panel.width - 48f, panel.height - 174f);
        GUI.Box(listRect, string.Empty);
        DrawQuestList(InnerRect(listRect, 10f));
    }

    private void DrawQuestList(Rect viewRect)
    {
        if (questLog == null)
        {
            questLog = PlayerQuestLog.GetOrAdd(gameObject);
        }

        List<QuestDefinition> quests = GetVisibleQuests();
        if (quests.Count == 0)
        {
            GUI.Label(viewRect, "No active quests yet.", smallLabelStyle);
            return;
        }

        float cardHeight = 104f;
        float gap = 10f;
        Rect contentRect = new Rect(0f, 0f, viewRect.width - 18f, Mathf.Max(viewRect.height, quests.Count * (cardHeight + gap)));
        questScrollPosition = GUI.BeginScrollView(viewRect, questScrollPosition, contentRect, false, true);

        for (int index = 0; index < quests.Count; index++)
        {
            Rect cardRect = new Rect(4f, index * (cardHeight + gap), contentRect.width - 8f, cardHeight);
            DrawQuestCard(cardRect, quests[index]);
        }

        GUI.EndScrollView();
    }

    private void DrawQuestCard(Rect cardRect, QuestDefinition quest)
    {
        DrawTintRect(cardRect, slotTint);
        QuestState state = questLog != null ? questLog.GetQuestState(quest.questId) : QuestState.Inactive;
        string stateText = state switch
        {
            QuestState.Active => "In Progress",
            QuestState.ReadyToComplete => "Return to NPC",
            QuestState.Completed => "Completed",
            _ => state.ToString()
        };

        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 8f, cardRect.width - 20f, 20f), quest.title, questTitleStyle);
        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 30f, cardRect.width - 20f, 18f), stateText, questStateStyle);
        string objectiveText = questLog != null ? questLog.GetObjectiveProgressText(quest) : string.Empty;
        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 52f, cardRect.width - 20f, cardRect.height - 58f), objectiveText, smallLabelStyle);
    }

    private List<QuestDefinition> GetVisibleQuests()
    {
        List<QuestDefinition> quests = new List<QuestDefinition>();
        if (questLog == null)
        {
            return quests;
        }

        foreach (QuestDefinition quest in questLog.AllQuests)
        {
            if (quest == null)
            {
                continue;
            }

            QuestState state = questLog.GetQuestState(quest.questId);
            if (state == QuestState.Active || state == QuestState.ReadyToComplete || state == QuestState.Completed)
            {
                quests.Add(quest);
            }
        }

        return quests;
    }

    private void DrawEquipmentArtworkSlots(Rect leftPanel)
    {
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Weapon, weaponSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Helmet, helmetSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Ring, ringSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Necklace, necklaceSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Armor, armorSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Gloves, glovesSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Talisman, talismanSlotRect);
        DrawEquipmentSlot(leftPanel, EquipmentSlot.Boots, bootsSlotRect);
    }

    private void DrawEquipmentSlot(Rect panel, EquipmentSlot equipmentSlot, Rect normalizedRect)
    {
        Rect slotRect = ScaleRect(panel, normalizedRect);
        ItemDefinition equippedItem = inventory != null ? inventory.GetEquippedItem(equipmentSlot) : null;
        bool isHovered = slotRect.Contains(Event.current.mousePosition);

        if (showEquipmentSlotRanges)
        {
            DrawTintRect(slotRect, equippedItem != null ? equippedSlotTint : equipmentSlotRangeTint);
            GUI.Label(InnerRect(slotRect, 4f), GetEquipmentSlotLabel(equipmentSlot), smallLabelStyle);
        }

        if (equippedItem == null)
        {
            return;
        }

        float iconSize = Mathf.Min(slotRect.width, slotRect.height) * 0.58f;
        Rect iconRect = new Rect(
            slotRect.center.x - iconSize * 0.5f,
            slotRect.center.y - iconSize * 0.5f,
            iconSize,
            iconSize);

        DrawArtworkItemIcon(iconRect, equippedItem);
        if (isHovered)
        {
            DrawItemTooltip(equippedItem, "Equipped - click to unequip");
        }

        if (GUI.Button(slotRect, GUIContent.none, GUIStyle.none))
        {
            inventory?.Unequip(equipmentSlot);
        }
    }

    private void DrawQuickArtworkSlots(Rect leftPanel)
    {
        EnsureQuickSlotLayout();

        for (int index = 0; index < quickConsumableSlotRects.Length; index++)
        {
            Rect slotRect = ScaleRect(leftPanel, quickConsumableSlotRects[index]);
            bool isSelected = index == GetClampedSelectedQuickSlotIndex();
            bool isHovered = slotRect.Contains(Event.current.mousePosition);
            DrawTintRect(slotRect, isSelected ? selectedQuickSlotTint : isHovered ? slotHoverTint : slotTint);

            ItemDefinition item = inventory != null ? inventory.GetQuickSlotItem(index) : null;
            if (item != null)
            {
                DrawArtworkItemIcon(InnerRect(slotRect, slotRect.width * 0.18f), item);
                int count = inventory.GetItemCount(item.itemId);
                if (count > 1)
                {
                    GUI.Label(new Rect(slotRect.x, slotRect.yMax - 20f, slotRect.width - 4f, 18f), $"x{count}", quantityStyle);
                }
            }
            else
            {
                GUI.Label(InnerRect(slotRect, slotRect.width * 0.18f), $"{index + 1}", titleStyle);
            }

            if (isHovered)
            {
                string detail = item != null ? "Click to select. Press 1-4 to use." : "Click, then click a consumable to bind.";
                DrawItemTooltip(item != null ? item.displayName : $"Quick Slot {index + 1}", detail);
            }

            if (GUI.Button(slotRect, GUIContent.none, GUIStyle.none))
            {
                selectedQuickSlotIndex = index;
            }
        }
    }

    private void DrawArtworkCloseButton(Rect rightPanel)
    {
        Rect buttonRect = ScaleRect(rightPanel, 0.70f, 0.935f, 0.18f, 0.04f);
        Color previousColor = GUI.color;
        GUI.color = new Color(0.06f, 0.045f, 0.08f, 0.78f);

        if (GUI.Button(buttonRect, "Close"))
        {
            CloseInventory();
        }

        GUI.color = previousColor;
    }

    private void DrawFallbackBag2Panel(Rect rightPanel)
    {
        DrawTintRect(rightPanel, fallbackBag2Tint);
        Rect inner = InnerRect(rightPanel, rightPanel.width * 0.035f);
        DrawTintRect(inner, new Color(0.1f, 0.08f, 0.14f, 0.42f));
    }

    private bool DrawArtworkItemCell(Rect cellRect, InventorySlot slot, bool showNameOnHover, bool allowEquipClick)
    {
        bool isHovered = cellRect.Contains(Event.current.mousePosition);
        bool isEquipped = inventory != null && inventory.IsEquipped(slot);
        DrawTintRect(cellRect, isEquipped ? equippedSlotTint : isHovered ? slotHoverTint : slotTint);

        if (slot == null || slot.IsEmpty)
        {
            return false;
        }

        Rect iconRect = InnerRect(cellRect, cellRect.width * 0.16f);
        DrawArtworkItemIcon(iconRect, slot);

        if (slot.quantity > 1)
        {
            GUI.Label(new Rect(cellRect.x, cellRect.yMax - 20f, cellRect.width - 4f, 18f), $"x{slot.quantity}", quantityStyle);
        }

        if (isEquipped)
        {
            GUI.Label(new Rect(cellRect.x + 3f, cellRect.y + 2f, cellRect.width - 6f, 18f), "E", quantityStyle);
        }

        if (showNameOnHover && isHovered)
        {
            DrawItemTooltip(slot);
        }

        return allowEquipClick
            && slot.item != null
            && GUI.Button(cellRect, GUIContent.none, GUIStyle.none);
    }

    private void DrawArtworkItemIcon(Rect iconRect, InventorySlot slot)
    {
        if (slot == null || slot.item == null || slot.item.icon == null)
        {
            GUI.Label(iconRect, "?", titleStyle);
            return;
        }

        DrawArtworkItemIcon(iconRect, slot.item);
    }

    private void DrawItemTooltip(InventorySlot slot)
    {
        string displayName = slot.item != null ? slot.item.displayName : slot.ItemId;
        string detail = slot.item != null ? $"{slot.item.CategoryLabel} / {slot.item.DetailLabel}" : string.Empty;
        DrawItemTooltip(displayName, detail);
    }

    private void DrawArtworkItemIcon(Rect iconRect, ItemDefinition item)
    {
        if (item == null || item.icon == null)
        {
            GUI.Label(iconRect, "?", titleStyle);
            return;
        }

        SpriteGuiUtility.DrawSprite(iconRect, item.icon);
    }

    private void DrawItemTooltip(ItemDefinition item, string extraLine)
    {
        if (item == null)
        {
            return;
        }

        string detail = $"{item.CategoryLabel} / {item.DetailLabel}";
        if (!string.IsNullOrWhiteSpace(extraLine))
        {
            detail = $"{detail}\n{extraLine}";
        }

        DrawItemTooltip(item.displayName, detail);
    }

    private void DrawItemTooltip(string displayName, string detail)
    {
        Vector2 mouse = Event.current.mousePosition;
        Rect tooltipRect = new Rect(mouse.x + 16f, mouse.y + 16f, 210f, string.IsNullOrWhiteSpace(detail) || !detail.Contains("\n") ? 54f : 72f);

        DrawTintRect(tooltipRect, new Color(0.025f, 0.02f, 0.035f, 0.94f));
        GUI.Label(new Rect(tooltipRect.x + 10f, tooltipRect.y + 8f, tooltipRect.width - 20f, 20f), displayName, itemNameStyle);
        GUI.Label(new Rect(tooltipRect.x + 10f, tooltipRect.y + 30f, tooltipRect.width - 20f, tooltipRect.height - 36f), detail, smallLabelStyle);
    }

    private List<InventorySlot> GetNonEmptySlots()
    {
        List<InventorySlot> slots = new List<InventorySlot>();
        if (inventory == null)
        {
            return slots;
        }

        for (int index = 0; index < inventory.Slots.Count; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            if (slot != null && !slot.IsEmpty)
            {
                slots.Add(slot);
            }
        }

        return slots;
    }

    private static string GetEquipmentSlotLabel(EquipmentSlot slot)
    {
        return slot switch
        {
            EquipmentSlot.Weapon => "Weapon",
            EquipmentSlot.Helmet => "Helmet",
            EquipmentSlot.Armor => "Armor",
            EquipmentSlot.Gloves => "Gloves",
            EquipmentSlot.Boots => "Boots",
            EquipmentSlot.Ring => "Ring",
            EquipmentSlot.Necklace => "Neck",
            EquipmentSlot.Talisman => "Talisman",
            _ => string.Empty
        };
    }

    private void GetArtworkPanelRects(Texture2D leftArtwork, Texture2D rightArtwork, out Rect leftPanel, out Rect rightPanel)
    {
        float leftAspect = GetTextureAspect(leftArtwork, 0.885f);
        float rightAspect = GetTextureAspect(rightArtwork, 0.82f);
        float gapAspect = 0.035f;
        float maxWidth = Screen.width * 0.96f;
        float maxHeight = Screen.height * 0.92f;
        float height = Mathf.Min(maxHeight, maxWidth / (leftAspect + gapAspect + rightAspect));
        float leftWidth = height * leftAspect;
        float rightWidth = height * rightAspect;
        float gap = height * gapAspect;
        float startX = (Screen.width - leftWidth - gap - rightWidth) * 0.5f;
        float startY = (Screen.height - height) * 0.5f;

        leftPanel = new Rect(startX, startY, leftWidth, height);
        rightPanel = new Rect(startX + leftWidth + gap, startY, rightWidth, height);
    }

    private static float GetTextureAspect(Texture2D texture, float fallback)
    {
        return texture != null && texture.height > 0
            ? texture.width / (float)texture.height
            : fallback;
    }

    private static Rect ScaleRect(Rect parent, float x, float y, float width, float height)
    {
        return new Rect(
            parent.x + parent.width * x,
            parent.y + parent.height * y,
            parent.width * width,
            parent.height * height);
    }

    private static Rect ScaleRect(Rect parent, Rect normalizedRect)
    {
        return ScaleRect(parent, normalizedRect.x, normalizedRect.y, normalizedRect.width, normalizedRect.height);
    }

    private void HandleQuickConsumableInput()
    {
        if (isOpen || DeveloperModifier.IsAnyOpen || GameplayPauseMenu.IsAnyOpen || GoddessStatue.HasOpenPanel)
        {
            return;
        }

        if (inventory == null || playerHealth == null || playerHealth.IsDead)
        {
            return;
        }

        EnsureQuickKeyArray();
        for (int index = 0; index < quickConsumableKeys.Length; index++)
        {
            if (Input.GetKeyDown(quickConsumableKeys[index]))
            {
                inventory.UseQuickSlot(index, playerHealth, playerResources);
            }
        }
    }

    private int GetClampedSelectedQuickSlotIndex()
    {
        EnsureQuickSlotLayout();
        selectedQuickSlotIndex = Mathf.Clamp(selectedQuickSlotIndex, 0, quickConsumableSlotRects.Length - 1);
        return selectedQuickSlotIndex;
    }

    private void EnsureQuickSlotLayout()
    {
        if (quickConsumableSlotRects != null && quickConsumableSlotRects.Length == 4)
        {
            return;
        }

        quickConsumableSlotRects = new[]
        {
            new Rect(0.112f, 0.815f, 0.155f, 0.135f),
            new Rect(0.306f, 0.815f, 0.155f, 0.135f),
            new Rect(0.500f, 0.815f, 0.155f, 0.135f),
            new Rect(0.694f, 0.815f, 0.155f, 0.135f)
        };
    }

    private void EnsureQuickKeyArray()
    {
        if (quickConsumableKeys != null && quickConsumableKeys.Length == 4)
        {
            return;
        }

        quickConsumableKeys = new[] { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };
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
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        smallLabelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            normal = { textColor = textColor }
        };

        itemNameStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor }
        };

        quantityStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        questTitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        questStateStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            normal = { textColor = new Color(0.58f, 0.92f, 1f, 1f) }
        };
    }

    private void ResolveBagArtwork()
    {
        if (bag1EquipmentArtwork == null && bagArtwork != null)
        {
            bag1EquipmentArtwork = bagArtwork;
        }

#if UNITY_EDITOR
        if (bag1EquipmentArtwork == null)
        {
            bag1EquipmentArtwork = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Generated/bag1.png");
        }

        if (bag2InventoryArtwork == null)
        {
            bag2InventoryArtwork = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Generated/bag2.png");
        }
#endif
    }

    private void OnDisable()
    {
        if (openInventory == this)
        {
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
            openInventory = null;
        }

        isOpen = false;
    }
}
