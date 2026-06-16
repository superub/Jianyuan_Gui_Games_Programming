using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInventory : MonoBehaviour
{
    private const string ItemDefinitionsResourcePath = "ItemDefinitions";

    [Header("Catalog")]
    public List<ItemDefinition> itemCatalog = new List<ItemDefinition>();

    [Header("Contents")]
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();
    [SerializeField] private List<EquipmentSaveEntry> equippedItems = new List<EquipmentSaveEntry>();
    [SerializeField] private string[] quickConsumableItemIds = new string[4];

    public event Action InventoryChanged;
    public IReadOnlyList<InventorySlot> Slots => slots;
    public IReadOnlyList<EquipmentSaveEntry> EquippedItems => equippedItems;
    public int QuickSlotCount => quickConsumableItemIds != null ? quickConsumableItemIds.Length : 0;

    private PlayerProgression playerProgression;

    public static PlayerInventory GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerInventory inventory = owner.GetComponent<PlayerInventory>();
        if (inventory == null)
        {
            inventory = owner.AddComponent<PlayerInventory>();
        }

        return inventory;
    }

    private void Awake()
    {
        playerProgression = PlayerProgression.GetOrAdd(gameObject);
        EnsureQuickSlotArray();
    }

    public bool AddItem(ItemDefinition item, int quantity)
    {
        if (item == null || quantity <= 0)
        {
            return false;
        }

        if (!itemCatalog.Contains(item))
        {
            itemCatalog.Add(item);
        }

        if (item.GrantsCurrency)
        {
            AddCurrency(item, quantity);
            return true;
        }

        int remaining = quantity;
        if (item.stackable)
        {
            for (int index = 0; index < slots.Count && remaining > 0; index++)
            {
                InventorySlot slot = slots[index];
                if (slot == null || slot.item != item || slot.quantity >= item.MaxStack)
                {
                    continue;
                }

                int accepted = Mathf.Min(remaining, item.MaxStack - slot.quantity);
                slot.quantity += accepted;
                remaining -= accepted;
            }
        }

        while (remaining > 0)
        {
            int accepted = item.stackable ? Mathf.Min(remaining, item.MaxStack) : 1;
            slots.Add(new InventorySlot(item, accepted));
            remaining -= accepted;
        }

        CleanupInvalidEquipment();
        CleanupInvalidQuickSlots();
        NotifyInventoryChanged();
        return true;
    }

    public bool RemoveItem(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0 || GetItemCount(itemId) < quantity)
        {
            return false;
        }

        int remaining = quantity;
        for (int index = slots.Count - 1; index >= 0 && remaining > 0; index--)
        {
            InventorySlot slot = slots[index];
            if (slot == null || slot.ItemId != itemId)
            {
                continue;
            }

            int removed = Mathf.Min(remaining, slot.quantity);
            slot.quantity -= removed;
            remaining -= removed;

            if (slot.quantity <= 0)
            {
                slots.RemoveAt(index);
            }
        }

        CleanupInvalidEquipment();
        CleanupInvalidQuickSlots();
        NotifyInventoryChanged();
        return true;
    }

    public bool TryEquip(InventorySlot inventorySlot)
    {
        if (inventorySlot == null || inventorySlot.IsEmpty)
        {
            return false;
        }

        ItemDefinition item = ResolveSlotItem(inventorySlot);
        return TryEquip(item);
    }

    public bool TryEquip(ItemDefinition item)
    {
        if (item == null || !item.IsEquipment || GetItemCount(item.itemId) <= 0)
        {
            return false;
        }

        EquipmentSaveEntry entry = GetOrCreateEquipmentEntry(item.Slot);
        if (entry.itemId == item.itemId)
        {
            return false;
        }

        entry.itemId = item.itemId;
        NotifyInventoryChanged();
        return true;
    }

    public bool Unequip(EquipmentSlot slot)
    {
        if (slot == EquipmentSlot.None)
        {
            return false;
        }

        EquipmentSaveEntry entry = GetEquipmentEntry(slot);
        if (entry == null || string.IsNullOrWhiteSpace(entry.itemId))
        {
            return false;
        }

        entry.itemId = string.Empty;
        NotifyInventoryChanged();
        return true;
    }

    public bool IsEquipped(InventorySlot inventorySlot)
    {
        if (inventorySlot == null || inventorySlot.IsEmpty)
        {
            return false;
        }

        ItemDefinition item = ResolveSlotItem(inventorySlot);
        return item != null && GetEquippedItem(item.Slot) == item;
    }

    public ItemDefinition GetQuickSlotItem(int slotIndex)
    {
        EnsureQuickSlotArray();
        if (slotIndex < 0 || slotIndex >= quickConsumableItemIds.Length)
        {
            return null;
        }

        string itemId = quickConsumableItemIds[slotIndex];
        if (string.IsNullOrWhiteSpace(itemId) || GetItemCount(itemId) <= 0)
        {
            quickConsumableItemIds[slotIndex] = string.Empty;
            return null;
        }

        ItemDefinition item = ResolveItem(itemId);
        return item != null && item.IsConsumable ? item : null;
    }

    public bool AssignQuickSlot(int slotIndex, ItemDefinition item)
    {
        EnsureQuickSlotArray();
        if (slotIndex < 0 || slotIndex >= quickConsumableItemIds.Length || item == null || !item.IsConsumable)
        {
            return false;
        }

        quickConsumableItemIds[slotIndex] = item.itemId;
        NotifyInventoryChanged();
        return true;
    }

    public bool AssignFirstAvailableQuickSlot(ItemDefinition item)
    {
        EnsureQuickSlotArray();
        if (item == null || !item.IsConsumable)
        {
            return false;
        }

        for (int index = 0; index < quickConsumableItemIds.Length; index++)
        {
            if (quickConsumableItemIds[index] == item.itemId)
            {
                return true;
            }
        }

        for (int index = 0; index < quickConsumableItemIds.Length; index++)
        {
            if (GetQuickSlotItem(index) == null)
            {
                return AssignQuickSlot(index, item);
            }
        }

        return AssignQuickSlot(0, item);
    }

    public void ClearQuickSlot(int slotIndex)
    {
        EnsureQuickSlotArray();
        if (slotIndex < 0 || slotIndex >= quickConsumableItemIds.Length)
        {
            return;
        }

        quickConsumableItemIds[slotIndex] = string.Empty;
        NotifyInventoryChanged();
    }

    public bool UseQuickSlot(int slotIndex, PlayerHealth playerHealth, PlayerResources playerResources)
    {
        ItemDefinition item = GetQuickSlotItem(slotIndex);
        if (item == null || GetItemCount(item.itemId) <= 0)
        {
            return false;
        }

        bool applied = ApplyConsumableEffect(item, playerHealth, playerResources);
        if (!applied)
        {
            return false;
        }

        RemoveItem(item.itemId, 1);
        return true;
    }

    public int GetItemCount(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return 0;
        }

        int count = 0;
        foreach (InventorySlot slot in slots)
        {
            if (slot != null && slot.ItemId == itemId)
            {
                count += Mathf.Max(0, slot.quantity);
            }
        }

        return count;
    }

    public ItemDefinition GetEquippedItem(EquipmentSlot slot)
    {
        if (slot == EquipmentSlot.None)
        {
            return null;
        }

        EquipmentSaveEntry entry = GetEquipmentEntry(slot);
        if (entry == null || string.IsNullOrWhiteSpace(entry.itemId))
        {
            return null;
        }

        ItemDefinition item = ResolveItem(entry.itemId);
        if (item == null || item.Slot != slot || GetItemCount(item.itemId) <= 0)
        {
            entry.itemId = string.Empty;
            return null;
        }

        return item;
    }

    public InventorySaveEntry[] BuildSaveData()
    {
        List<InventorySaveEntry> saveEntries = new List<InventorySaveEntry>();
        foreach (InventorySlot slot in slots)
        {
            if (slot == null || slot.IsEmpty)
            {
                continue;
            }

            saveEntries.Add(new InventorySaveEntry
            {
                itemId = slot.ItemId,
                quantity = slot.quantity
            });
        }

        return saveEntries.ToArray();
    }

    public EquipmentSaveEntry[] BuildEquipmentSaveData()
    {
        List<EquipmentSaveEntry> saveEntries = new List<EquipmentSaveEntry>();
        foreach (EquipmentSaveEntry equippedItem in equippedItems)
        {
            if (equippedItem == null || equippedItem.slot == EquipmentSlot.None || string.IsNullOrWhiteSpace(equippedItem.itemId))
            {
                continue;
            }

            saveEntries.Add(new EquipmentSaveEntry
            {
                slot = equippedItem.slot,
                itemId = equippedItem.itemId
            });
        }

        return saveEntries.ToArray();
    }

    public string[] BuildQuickSlotSaveData()
    {
        EnsureQuickSlotArray();
        string[] saveEntries = new string[quickConsumableItemIds.Length];
        for (int index = 0; index < quickConsumableItemIds.Length; index++)
        {
            saveEntries[index] = quickConsumableItemIds[index] ?? string.Empty;
        }

        return saveEntries;
    }

    public void ApplySaveData(InventorySaveEntry[] saveEntries)
    {
        ApplySaveData(saveEntries, null);
    }

    public void ApplySaveData(InventorySaveEntry[] saveEntries, EquipmentSaveEntry[] equipmentSaveEntries)
    {
        ApplySaveData(saveEntries, equipmentSaveEntries, null);
    }

    public void ApplySaveData(InventorySaveEntry[] saveEntries, EquipmentSaveEntry[] equipmentSaveEntries, string[] quickSlotItemIds)
    {
        slots.Clear();
        equippedItems.Clear();
        EnsureQuickSlotArray();
        for (int index = 0; index < quickConsumableItemIds.Length; index++)
        {
            quickConsumableItemIds[index] = quickSlotItemIds != null && index < quickSlotItemIds.Length
                ? quickSlotItemIds[index]
                : string.Empty;
        }

        if (saveEntries == null)
        {
            NotifyInventoryChanged();
            return;
        }

        foreach (InventorySaveEntry saveEntry in saveEntries)
        {
            if (saveEntry == null || string.IsNullOrWhiteSpace(saveEntry.itemId) || saveEntry.quantity <= 0)
            {
                continue;
            }

            ItemDefinition item = ResolveItem(saveEntry.itemId);
            if (item != null)
            {
                slots.Add(new InventorySlot(item, saveEntry.quantity));
            }
            else
            {
                slots.Add(new InventorySlot(saveEntry.itemId, saveEntry.quantity));
            }
        }

        ApplyEquipmentSaveData(equipmentSaveEntries);
        CleanupInvalidEquipment();
        CleanupInvalidQuickSlots();
        NotifyInventoryChanged();
    }

    public ItemDefinition ResolveItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return null;
        }

        foreach (ItemDefinition item in itemCatalog)
        {
            if (item != null && item.itemId == itemId)
            {
                return item;
            }
        }

        ItemDefinition[] loadedItems = Resources.LoadAll<ItemDefinition>(ItemDefinitionsResourcePath);
        foreach (ItemDefinition item in loadedItems)
        {
            if (item != null && item.itemId == itemId)
            {
                if (!itemCatalog.Contains(item))
                {
                    itemCatalog.Add(item);
                }

                return item;
            }
        }

        return null;
    }

    private void ApplyEquipmentSaveData(EquipmentSaveEntry[] equipmentSaveEntries)
    {
        if (equipmentSaveEntries == null || equipmentSaveEntries.Length == 0)
        {
            return;
        }

        foreach (EquipmentSaveEntry saveEntry in equipmentSaveEntries)
        {
            if (saveEntry == null || saveEntry.slot == EquipmentSlot.None || string.IsNullOrWhiteSpace(saveEntry.itemId))
            {
                continue;
            }

            ItemDefinition item = ResolveItem(saveEntry.itemId);
            if (item == null || item.Slot != saveEntry.slot || GetItemCount(item.itemId) <= 0)
            {
                continue;
            }

            GetOrCreateEquipmentEntry(saveEntry.slot).itemId = item.itemId;
        }
    }

    private ItemDefinition ResolveSlotItem(InventorySlot inventorySlot)
    {
        if (inventorySlot == null || inventorySlot.IsEmpty)
        {
            return null;
        }

        if (inventorySlot.item == null)
        {
            inventorySlot.item = ResolveItem(inventorySlot.ItemId);
        }

        return inventorySlot.item;
    }

    private EquipmentSaveEntry GetEquipmentEntry(EquipmentSlot slot)
    {
        foreach (EquipmentSaveEntry entry in equippedItems)
        {
            if (entry != null && entry.slot == slot)
            {
                return entry;
            }
        }

        return null;
    }

    private EquipmentSaveEntry GetOrCreateEquipmentEntry(EquipmentSlot slot)
    {
        EquipmentSaveEntry entry = GetEquipmentEntry(slot);
        if (entry != null)
        {
            return entry;
        }

        entry = new EquipmentSaveEntry
        {
            slot = slot,
            itemId = string.Empty
        };
        equippedItems.Add(entry);
        return entry;
    }

    private void CleanupInvalidEquipment()
    {
        foreach (EquipmentSaveEntry entry in equippedItems)
        {
            if (entry == null || entry.slot == EquipmentSlot.None || string.IsNullOrWhiteSpace(entry.itemId))
            {
                continue;
            }

            ItemDefinition item = ResolveItem(entry.itemId);
            if (item == null || item.Slot != entry.slot || GetItemCount(item.itemId) <= 0)
            {
                entry.itemId = string.Empty;
            }
        }
    }

    private void CleanupInvalidQuickSlots()
    {
        EnsureQuickSlotArray();
        for (int index = 0; index < quickConsumableItemIds.Length; index++)
        {
            string itemId = quickConsumableItemIds[index];
            if (string.IsNullOrWhiteSpace(itemId))
            {
                continue;
            }

            ItemDefinition item = ResolveItem(itemId);
            if (item == null || !item.IsConsumable || GetItemCount(itemId) <= 0)
            {
                quickConsumableItemIds[index] = string.Empty;
            }
        }
    }

    private void EnsureQuickSlotArray()
    {
        if (quickConsumableItemIds != null && quickConsumableItemIds.Length == 4)
        {
            return;
        }

        string[] previousSlots = quickConsumableItemIds;
        quickConsumableItemIds = new string[4];
        if (previousSlots == null)
        {
            return;
        }

        for (int index = 0; index < Mathf.Min(previousSlots.Length, quickConsumableItemIds.Length); index++)
        {
            quickConsumableItemIds[index] = previousSlots[index];
        }
    }

    private bool ApplyConsumableEffect(ItemDefinition item, PlayerHealth playerHealth, PlayerResources playerResources)
    {
        bool applied = false;
        if (playerHealth != null)
        {
            applied |= playerHealth.RestoreHealth(item.restoreHealth);
        }

        if (playerResources != null)
        {
            applied |= playerResources.RestoreMana(item.restoreMana);
            applied |= playerResources.RestoreStamina(item.restoreStamina);
            applied |= playerResources.RestorePoise(item.restorePoise);
        }

        return applied;
    }

    private void AddCurrency(ItemDefinition item, int quantity)
    {
        if (playerProgression == null)
        {
            playerProgression = PlayerProgression.GetOrAdd(gameObject);
        }

        int totalValue = Mathf.Max(1, item.currencyValuePerItem) * quantity;
        if (item.currencyType == CurrencyType.AshEssence)
        {
            playerProgression?.AddAshEssence(totalValue);
        }

        NotifyInventoryChanged();
    }

    private void NotifyInventoryChanged()
    {
        InventoryChanged?.Invoke();
    }
}
