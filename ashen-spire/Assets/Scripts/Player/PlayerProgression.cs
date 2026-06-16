using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerProgression : MonoBehaviour
{
    public enum UpgradeType
    {
        Vitality,
        Mind,
        Fortitude,
        Endurance,
        Agility,
        Strength,
    }

    public enum SkillType
    {
        Dash,
        DoubleJump,
        Combo2,
        Combo3,
        EnchantedStrike,
        ChargeAttack,
        SwordWave,
        Ultimate
    }

    [Header("Currency")]
    public int startingAshEssence = 120;

    [Header("Upgrade Caps")]
    public int maxUpgradeLevel = 10;

    [Header("Vitality")]
    public int vitalityLevel;
    public int vitalityBonusPerLevel = 1;
    public int vitalityBaseCost = 30;
    public int vitalityCostStep = 20;

    [Header("Mind")]
    public int mindLevel;
    public int mindManaBonusPerLevel = 10;
    public int mindSpellDamageBonusPerLevel = 1;
    public int mindBaseCost = 30;
    public int mindCostStep = 20;

    [Header("Fortitude")]
    public int fortitudeLevel;
    public int fortitudeDefenseBonusPerLevel = 1;
    public int fortitudePoiseBonusPerLevel = 5;
    public int fortitudeBaseCost = 25;
    public int fortitudeCostStep = 15;

    [Header("Endurance")]
    public int enduranceLevel;
    public int enduranceStaminaBonusPerLevel = 10;
    public int enduranceBaseCost = 30;
    public int enduranceCostStep = 20;

    [Header("Agility")]
    public int agilityLevel;
    public float agilityMoveSpeedBonusPerLevel = 0.25f;
    public int agilityBaseCost = 30;
    public int agilityCostStep = 20;

    [Header("Strength")]
    public int strengthLevel;
    public int strengthBonusPerLevel = 1;
    public float strengthPoiseBonusPerLevel = 3f;
    public int strengthBaseCost = 35;
    public int strengthCostStep = 20;

    [Header("Skill Costs")]
    public int dashCost = 80;
    public int doubleJumpCost = 100;
    public int combo2Cost = 90;
    public int combo3Cost = 130;
    public int enchantedStrikeCost = 120;
    public int chargeAttackCost = 110;
    public int swordWaveCost = 140;
    public int ultimateCost = 220;

    [Header("Unlocked Skills")]
    public bool dashUnlocked;
    public bool doubleJumpUnlocked;
    public bool combo2Unlocked;
    public bool combo3Unlocked;
    public bool enchantedStrikeUnlocked;
    public bool chargeAttackUnlocked;
    public bool swordWaveUnlocked;
    public bool ultimateUnlocked;

    public event Action ProgressionChanged;

    public int AshEssence => ashEssence;
    public int MaxHealthBonus => vitalityLevel * Mathf.Max(0, vitalityBonusPerLevel);
    public int MaxManaBonus => mindLevel * Mathf.Max(0, mindManaBonusPerLevel);
    public int SpellDamageBonus => mindLevel * Mathf.Max(0, mindSpellDamageBonusPerLevel);
    public int DefenseBonus => fortitudeLevel * Mathf.Max(0, fortitudeDefenseBonusPerLevel);
    public int MaxPoiseBonus => fortitudeLevel * Mathf.Max(0, fortitudePoiseBonusPerLevel);
    public int MaxStaminaBonus => enduranceLevel * Mathf.Max(0, enduranceStaminaBonusPerLevel);
    public float MoveSpeedBonus => agilityLevel * Mathf.Max(0f, agilityMoveSpeedBonusPerLevel);
    public int AttackBonus => strengthLevel * Mathf.Max(0, strengthBonusPerLevel);
    public float PoiseDamageBonus => strengthLevel * Mathf.Max(0f, strengthPoiseBonusPerLevel);

    private int ashEssence;
    private PlayerHealth playerHealth;
    private PlayerCombat playerCombat;
    private PlayerMovement playerMovement;
    private PlayerResources playerResources;
    private PlayerInventory playerInventory;
    private bool inventorySubscribed;

    public static PlayerProgression GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerProgression progression = owner.GetComponent<PlayerProgression>();
        if (progression == null)
        {
            progression = owner.AddComponent<PlayerProgression>();
        }

        return progression;
    }

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerCombat = GetComponent<PlayerCombat>();
        playerMovement = GetComponent<PlayerMovement>();
        playerResources = PlayerResources.GetOrAdd(gameObject);
        playerInventory = GetComponent<PlayerInventory>();
        SubscribeInventoryChanged();

        if (ashEssence <= 0)
        {
            ashEssence = Mathf.Max(0, startingAshEssence);
        }

        ApplyProgressionBonuses(false);
    }

    private void Start()
    {
        SubscribeInventoryChanged();
        ApplyProgressionBonuses(false);
        NotifyProgressionChanged();
    }

    private void OnDestroy()
    {
        if (playerInventory != null && inventorySubscribed)
        {
            playerInventory.InventoryChanged -= HandleInventoryChanged;
        }
    }

    public bool TryUpgrade(UpgradeType type)
    {
        if (GetLevel(type) >= Mathf.Max(1, maxUpgradeLevel))
        {
            return false;
        }

        int cost = GetUpgradeCost(type);
        if (ashEssence < cost)
        {
            return false;
        }

        ashEssence -= cost;

        switch (type)
        {
            case UpgradeType.Vitality:
                vitalityLevel++;
                break;
            case UpgradeType.Mind:
                mindLevel++;
                break;
            case UpgradeType.Fortitude:
                fortitudeLevel++;
                break;
            case UpgradeType.Endurance:
                enduranceLevel++;
                break;
            case UpgradeType.Agility:
                agilityLevel++;
                break;
            case UpgradeType.Strength:
                strengthLevel++;
                break;
        }

        ApplyProgressionBonuses(type == UpgradeType.Vitality, type == UpgradeType.Mind || type == UpgradeType.Fortitude || type == UpgradeType.Endurance);
        NotifyProgressionChanged();
        return true;
    }

    public bool TryUnlockSkill(SkillType skill)
    {
        if (HasSkill(skill) || IsPlaceholderSkill(skill))
        {
            return false;
        }

        if (!MeetsSkillPrerequisites(skill))
        {
            return false;
        }

        int cost = GetSkillCost(skill);
        if (ashEssence < cost)
        {
            return false;
        }

        ashEssence -= cost;
        SetSkillUnlocked(skill, true);
        ApplyProgressionBonuses(false);
        NotifyProgressionChanged();
        return true;
    }

    public void AddAshEssence(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        ashEssence += amount;
        NotifyProgressionChanged();
    }

    public void DeveloperSetAshEssence(int amount)
    {
        ashEssence = Mathf.Max(0, amount);
        NotifyProgressionChanged();
    }

    public void DeveloperUnlockSkill(SkillType skill)
    {
        if (IsPlaceholderSkill(skill))
        {
            return;
        }

        SetSkillUnlocked(skill, true);
        ApplyProgressionBonuses(false, true);
        NotifyProgressionChanged();
    }

    public void DeveloperUnlockAllSkills()
    {
        foreach (SkillType skill in Enum.GetValues(typeof(SkillType)))
        {
            if (!IsPlaceholderSkill(skill))
            {
                SetSkillUnlocked(skill, true);
            }
        }

        ApplyProgressionBonuses(false, true);
        NotifyProgressionChanged();
    }

    public bool TrySpendAshEssence(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (ashEssence < amount)
        {
            return false;
        }

        ashEssence -= amount;
        NotifyProgressionChanged();
        return true;
    }

    public void ApplySaveData(int savedAshEssence, int savedVitalityLevel, int savedStrengthLevel, int savedFortitudeLevel, bool healToFull)
    {
        ApplySaveData(
            savedAshEssence,
            savedVitalityLevel,
            savedStrengthLevel,
            savedFortitudeLevel,
            0,
            0,
            false,
            false,
            false,
            false,
            false,
            false,
            false,
            false,
            0,
            healToFull);
    }

    public void ApplySaveData(
        int savedAshEssence,
        int savedVitalityLevel,
        int savedStrengthLevel,
        int savedFortitudeLevel,
        int savedMindLevel,
        int savedEnduranceLevel,
        bool savedDashUnlocked,
        bool savedDoubleJumpUnlocked,
        bool savedCombo2Unlocked,
        bool savedCombo3Unlocked,
        bool savedEnchantedStrikeUnlocked,
        bool savedChargeAttackUnlocked,
        bool savedSwordWaveUnlocked,
        bool savedUltimateUnlocked,
        int savedAgilityLevel,
        bool healToFull)
    {
        int upgradeCap = Mathf.Max(0, maxUpgradeLevel);
        ashEssence = Mathf.Max(0, savedAshEssence);
        vitalityLevel = Mathf.Clamp(savedVitalityLevel, 0, upgradeCap);
        strengthLevel = Mathf.Clamp(savedStrengthLevel, 0, upgradeCap);
        fortitudeLevel = Mathf.Clamp(savedFortitudeLevel, 0, upgradeCap);
        mindLevel = Mathf.Clamp(savedMindLevel, 0, upgradeCap);
        enduranceLevel = Mathf.Clamp(savedEnduranceLevel, 0, upgradeCap);
        agilityLevel = Mathf.Clamp(savedAgilityLevel, 0, upgradeCap);
        dashUnlocked = savedDashUnlocked;
        doubleJumpUnlocked = savedDoubleJumpUnlocked;
        combo2Unlocked = savedCombo2Unlocked;
        combo3Unlocked = savedCombo3Unlocked && combo2Unlocked;
        enchantedStrikeUnlocked = savedEnchantedStrikeUnlocked;
        chargeAttackUnlocked = savedChargeAttackUnlocked;
        swordWaveUnlocked = savedSwordWaveUnlocked;
        ultimateUnlocked = savedUltimateUnlocked;

        ApplyProgressionBonuses(healToFull);
        NotifyProgressionChanged();
    }

    public int GetUpgradeCost(UpgradeType type)
    {
        return type switch
        {
            UpgradeType.Vitality => vitalityBaseCost + vitalityLevel * vitalityCostStep,
            UpgradeType.Mind => mindBaseCost + mindLevel * mindCostStep,
            UpgradeType.Fortitude => fortitudeBaseCost + fortitudeLevel * fortitudeCostStep,
            UpgradeType.Endurance => enduranceBaseCost + enduranceLevel * enduranceCostStep,
            UpgradeType.Agility => agilityBaseCost + agilityLevel * agilityCostStep,
            UpgradeType.Strength => strengthBaseCost + strengthLevel * strengthCostStep,
            _ => 999
        };
    }

    public int GetLevel(UpgradeType type)
    {
        return type switch
        {
            UpgradeType.Vitality => vitalityLevel,
            UpgradeType.Mind => mindLevel,
            UpgradeType.Fortitude => fortitudeLevel,
            UpgradeType.Endurance => enduranceLevel,
            UpgradeType.Agility => agilityLevel,
            UpgradeType.Strength => strengthLevel,
            _ => 0
        };
    }

    public bool HasSkill(SkillType skill)
    {
        return skill switch
        {
            SkillType.Dash => dashUnlocked,
            SkillType.DoubleJump => doubleJumpUnlocked,
            SkillType.Combo2 => combo2Unlocked,
            SkillType.Combo3 => combo3Unlocked,
            SkillType.EnchantedStrike => enchantedStrikeUnlocked,
            SkillType.ChargeAttack => chargeAttackUnlocked,
            SkillType.SwordWave => swordWaveUnlocked,
            SkillType.Ultimate => ultimateUnlocked,
            _ => false
        };
    }

    public int GetSkillCost(SkillType skill)
    {
        return skill switch
        {
            SkillType.Dash => dashCost,
            SkillType.DoubleJump => doubleJumpCost,
            SkillType.Combo2 => combo2Cost,
            SkillType.Combo3 => combo3Cost,
            SkillType.EnchantedStrike => enchantedStrikeCost,
            SkillType.ChargeAttack => chargeAttackCost,
            SkillType.SwordWave => swordWaveCost,
            SkillType.Ultimate => ultimateCost,
            _ => 0
        };
    }

    public string GetSkillName(SkillType skill)
    {
        return skill switch
        {
            SkillType.Dash => "Dash",
            SkillType.DoubleJump => "Double Jump",
            SkillType.Combo2 => "Second Attack",
            SkillType.Combo3 => "Third Attack",
            SkillType.EnchantedStrike => "Enchanted Strike",
            SkillType.ChargeAttack => "Charge Attack",
            SkillType.SwordWave => "Sword Wave",
            SkillType.Ultimate => "Ultimate",
            _ => skill.ToString()
        };
    }

    public string GetSkillDescription(SkillType skill)
    {
        return skill switch
        {
            SkillType.Dash => "Unlock Shift/K dash movement.",
            SkillType.DoubleJump => "Unlock a second jump while airborne.",
            SkillType.Combo2 => "Unlock the second hit of normal attack combo.",
            SkillType.Combo3 => "Unlock the third hit of normal attack combo.",
            SkillType.EnchantedStrike => "Press F to spend mana and enchant attacks for 5 seconds.",
            SkillType.ChargeAttack => "Hold U, then release for a heavy poise-breaking strike.",
            SkillType.SwordWave => "Press I to spend mana and fire a ranged sword wave.",
            SkillType.Ultimate => "Press O to spend mana and release a large area attack.",
            _ => string.Empty
        };
    }

    public bool CanUnlockSkill(SkillType skill)
    {
        return !HasSkill(skill)
            && !IsPlaceholderSkill(skill)
            && MeetsSkillPrerequisites(skill)
            && ashEssence >= GetSkillCost(skill);
    }

    public bool MeetsSkillPrerequisites(SkillType skill)
    {
        return skill switch
        {
            SkillType.Combo3 => combo2Unlocked,
            SkillType.SwordWave => enchantedStrikeUnlocked,
            SkillType.Ultimate => swordWaveUnlocked,
            _ => true
        };
    }

    private void ApplyProgressionBonuses(bool healToFull, bool fillAddedResources = false)
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }

        if (playerCombat == null)
        {
            playerCombat = GetComponent<PlayerCombat>();
        }

        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (playerResources == null)
        {
            playerResources = PlayerResources.GetOrAdd(gameObject);
        }

        SubscribeInventoryChanged();

        int equipmentAttackBonus = 0;
        int equipmentDefenseBonus = 0;
        int equipmentMaxHealthBonus = 0;
        int equipmentMaxManaBonus = 0;
        int equipmentMaxStaminaBonus = 0;
        float equipmentPoiseBonus = 0f;
        float equipmentAgilityBonus = 0f;
        CollectEquipmentBonuses(
            ref equipmentAttackBonus,
            ref equipmentDefenseBonus,
            ref equipmentMaxHealthBonus,
            ref equipmentMaxManaBonus,
            ref equipmentMaxStaminaBonus,
            ref equipmentPoiseBonus,
            ref equipmentAgilityBonus);

        playerHealth?.SetProgressionModifiers(MaxHealthBonus + equipmentMaxHealthBonus, DefenseBonus + equipmentDefenseBonus, healToFull);
        playerCombat?.SetAttackBonus(AttackBonus + equipmentAttackBonus);
        playerCombat?.SetPoiseDamageBonus(PoiseDamageBonus + equipmentPoiseBonus);
        playerCombat?.SetSpellDamageBonus(SpellDamageBonus);
        playerCombat?.SetCombatSkillUnlocks(GetUnlockedComboCount(), enchantedStrikeUnlocked, chargeAttackUnlocked, swordWaveUnlocked, ultimateUnlocked);
        playerResources?.SetProgressionModifiers(
            MaxStaminaBonus + equipmentMaxStaminaBonus,
            MaxManaBonus + equipmentMaxManaBonus,
            MaxPoiseBonus + Mathf.RoundToInt(equipmentPoiseBonus),
            fillAddedResources);
        playerMovement?.SetAbilityUnlocks(dashUnlocked, doubleJumpUnlocked);
        playerMovement?.SetProgressionMoveSpeedBonus(MoveSpeedBonus + equipmentAgilityBonus);
    }

    private void CollectEquipmentBonuses(
        ref int attackBonus,
        ref int defenseBonus,
        ref int maxHealthBonus,
        ref int maxManaBonus,
        ref int maxStaminaBonus,
        ref float poiseBonus,
        ref float agilityBonus)
    {
        if (playerInventory == null)
        {
            return;
        }

        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Weapon), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Helmet), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Armor), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Gloves), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Boots), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Ring), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Necklace), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
        AddEquipmentBonuses(playerInventory.GetEquippedItem(EquipmentSlot.Talisman), ref attackBonus, ref defenseBonus, ref maxHealthBonus, ref maxManaBonus, ref maxStaminaBonus, ref poiseBonus, ref agilityBonus);
    }

    private static void AddEquipmentBonuses(
        ItemDefinition item,
        ref int attackBonus,
        ref int defenseBonus,
        ref int maxHealthBonus,
        ref int maxManaBonus,
        ref int maxStaminaBonus,
        ref float poiseBonus,
        ref float agilityBonus)
    {
        if (item == null)
        {
            return;
        }

        attackBonus += Mathf.Max(0, item.weaponAttackBonus);
        defenseBonus += Mathf.Max(0, item.defenseBonus);
        maxHealthBonus += Mathf.Max(0, item.maxHealthBonus);
        maxManaBonus += Mathf.Max(0, item.maxManaBonus);
        maxStaminaBonus += Mathf.Max(0, item.maxStaminaBonus);
        poiseBonus += Mathf.Max(0f, item.poiseBonus);
        agilityBonus += Mathf.Max(0f, item.agilityBonus);
    }

    private void SubscribeInventoryChanged()
    {
        if (inventorySubscribed)
        {
            return;
        }

        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }

        if (playerInventory == null)
        {
            return;
        }

        playerInventory.InventoryChanged += HandleInventoryChanged;
        inventorySubscribed = true;
    }

    private void HandleInventoryChanged()
    {
        ApplyProgressionBonuses(false);
        NotifyProgressionChanged();
    }

    private int GetUnlockedComboCount()
    {
        if (combo3Unlocked)
        {
            return 3;
        }

        return combo2Unlocked ? 2 : 1;
    }

    private static bool IsPlaceholderSkill(SkillType skill)
    {
        return false;
    }

    private void SetSkillUnlocked(SkillType skill, bool unlocked)
    {
        switch (skill)
        {
            case SkillType.Dash:
                dashUnlocked = unlocked;
                break;
            case SkillType.DoubleJump:
                doubleJumpUnlocked = unlocked;
                break;
            case SkillType.Combo2:
                combo2Unlocked = unlocked;
                break;
            case SkillType.Combo3:
                combo3Unlocked = unlocked;
                break;
            case SkillType.EnchantedStrike:
                enchantedStrikeUnlocked = unlocked;
                break;
            case SkillType.ChargeAttack:
                chargeAttackUnlocked = unlocked;
                break;
            case SkillType.SwordWave:
                swordWaveUnlocked = unlocked;
                break;
            case SkillType.Ultimate:
                ultimateUnlocked = unlocked;
                break;
        }
    }

    private void NotifyProgressionChanged()
    {
        ProgressionChanged?.Invoke();
    }
}
