using System;
using UnityEngine;

[Serializable]
public class GameSaveData
{
    public int version = 8;
    public int saveSlot = 1;
    public string savedAtUtc;
    public string sceneName;
    public Vector3 playerPosition;
    public int currentHealth;
    public int ashEssence;
    public int vitalityLevel;
    public int mindLevel;
    public int strengthLevel;
    public int fortitudeLevel;
    public int enduranceLevel;
    public int agilityLevel;
    public float currentStamina;
    public float currentMana;
    public float currentPoise;
    public bool dashUnlocked;
    public bool doubleJumpUnlocked;
    public bool combo2Unlocked;
    public bool combo3Unlocked;
    public bool enchantedStrikeUnlocked;
    public bool chargeAttackUnlocked;
    public bool swordWaveUnlocked;
    public bool ultimateUnlocked;
    public InventorySaveEntry[] inventoryItems;
    public EquipmentSaveEntry[] equipmentItems;
    public string[] quickConsumableItemIds;
    public QuestSaveEntry[] questEntries;
}
