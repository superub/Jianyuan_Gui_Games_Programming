using System;

[Serializable]
public class InventorySlot
{
    public ItemDefinition item;
    public string savedItemId;
    public int quantity;

    public string ItemId => item != null ? item.itemId : savedItemId;
    public bool IsEmpty => string.IsNullOrWhiteSpace(ItemId) || quantity <= 0;

    public InventorySlot(ItemDefinition item, int quantity)
    {
        this.item = item;
        savedItemId = item != null ? item.itemId : string.Empty;
        this.quantity = quantity;
    }

    public InventorySlot(string itemId, int quantity)
    {
        savedItemId = itemId;
        this.quantity = quantity;
    }
}
