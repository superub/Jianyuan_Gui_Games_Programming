using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Ashen Spire/Inventory/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Header("Identity")]
    public string itemId = "new_item";
    public string displayName = "New Item";
    [TextArea] public string description;
    public ItemType itemType = ItemType.Material;
    public Sprite icon;

    [Header("Classification")]
    public MaterialType materialType = MaterialType.None;
    public ConsumableType consumableType = ConsumableType.None;

    [Header("Stacking")]
    public bool stackable = true;
    public int maxStack = 99;

    [Header("Currency")]
    public CurrencyType currencyType = CurrencyType.None;
    public int currencyValuePerItem = 1;

    [Header("Consumable Effects")]
    public int restoreHealth;
    public int restoreMana;
    public int restoreStamina;
    public int restorePoise;

    [Header("Equipment Stats")]
    public int weaponAttackBonus;
    public int defenseBonus;
    public int maxHealthBonus;
    public int maxManaBonus;
    public int maxStaminaBonus;
    public float poiseBonus;
    public float agilityBonus;

    [Header("Weapon Element")]
    public WeaponElementType weaponElement = WeaponElementType.None;
    public float elementDuration = 4f;
    public float frostSlowMultiplier = 0.55f;
    public int burnDamagePerTick = 1;
    public float burnTickInterval = 1f;
    public int poisonDamagePerTick = 1;
    public float poisonTickInterval = 1.2f;

    public bool GrantsCurrency => itemType == ItemType.Currency && currencyType != CurrencyType.None;
    public bool IsMaterial => itemType == ItemType.Material;
    public bool IsConsumable => itemType == ItemType.Consumable;
    public bool IsEquipment => GetEquipmentSlot(itemType) != EquipmentSlot.None;
    public EquipmentSlot Slot => GetEquipmentSlot(itemType);
    public int MaxStack => stackable ? Mathf.Max(1, maxStack) : 1;
    public string CategoryLabel => GetCategoryLabel();
    public string DetailLabel => GetDetailLabel();

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            itemId = name;
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = name;
        }

        maxStack = Mathf.Max(1, maxStack);
        currencyValuePerItem = Mathf.Max(1, currencyValuePerItem);
        restoreHealth = Mathf.Max(0, restoreHealth);
        restoreMana = Mathf.Max(0, restoreMana);
        restoreStamina = Mathf.Max(0, restoreStamina);
        restorePoise = Mathf.Max(0, restorePoise);

        if (IsEquipment)
        {
            stackable = false;
            maxStack = 1;
            materialType = MaterialType.None;
            consumableType = ConsumableType.None;
            currencyType = CurrencyType.None;
        }

        if (itemType != ItemType.Weapon)
        {
            weaponElement = WeaponElementType.None;
        }

        elementDuration = Mathf.Max(0.1f, elementDuration);
        frostSlowMultiplier = Mathf.Clamp(frostSlowMultiplier, 0.05f, 1f);
        burnDamagePerTick = Mathf.Max(0, burnDamagePerTick);
        burnTickInterval = Mathf.Max(0.1f, burnTickInterval);
        poisonDamagePerTick = Mathf.Max(0, poisonDamagePerTick);
        poisonTickInterval = Mathf.Max(0.1f, poisonTickInterval);

        if (itemType != ItemType.Material)
        {
            materialType = MaterialType.None;
        }

        if (itemType != ItemType.Consumable)
        {
            consumableType = ConsumableType.None;
            restoreHealth = 0;
            restoreMana = 0;
            restoreStamina = 0;
            restorePoise = 0;
        }

        if (itemType != ItemType.Currency)
        {
            currencyType = CurrencyType.None;
        }
    }

    public static EquipmentSlot GetEquipmentSlot(ItemType type)
    {
        return type switch
        {
            ItemType.Weapon => EquipmentSlot.Weapon,
            ItemType.Helmet => EquipmentSlot.Helmet,
            ItemType.Armor => EquipmentSlot.Armor,
            ItemType.Gloves => EquipmentSlot.Gloves,
            ItemType.Boots => EquipmentSlot.Boots,
            ItemType.Ring => EquipmentSlot.Ring,
            ItemType.Necklace => EquipmentSlot.Necklace,
            ItemType.Talisman => EquipmentSlot.Talisman,
            _ => EquipmentSlot.None
        };
    }

    private string GetCategoryLabel()
    {
        return itemType switch
        {
            ItemType.Currency => "Currency",
            ItemType.Material => "Material",
            ItemType.Consumable => "Consumable",
            ItemType.Weapon => "Weapon",
            ItemType.Helmet => "Helmet",
            ItemType.Armor => "Armor",
            ItemType.Gloves => "Gloves",
            ItemType.Boots => "Boots",
            ItemType.Ring => "Ring",
            ItemType.Necklace => "Necklace",
            ItemType.Talisman => "Talisman",
            ItemType.Quest => "Quest",
            _ => itemType.ToString()
        };
    }

    private string GetDetailLabel()
    {
        if (itemType == ItemType.Material && materialType != MaterialType.None)
        {
            return materialType.ToString();
        }

        if (itemType == ItemType.Consumable && consumableType != ConsumableType.None)
        {
            return consumableType.ToString();
        }

        if (IsEquipment)
        {
            return Slot.ToString();
        }

        if (itemType == ItemType.Currency && currencyType != CurrencyType.None)
        {
            return currencyType.ToString();
        }

        return CategoryLabel;
    }
}
