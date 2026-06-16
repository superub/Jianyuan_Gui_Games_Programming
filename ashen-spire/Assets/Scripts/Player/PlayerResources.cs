using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerResources : MonoBehaviour
{
    [Header("Stamina")]
    public int maxStamina = 100;
    public float staminaRegenPerSecond = 24f;
    public float staminaRegenDelay = 0.45f;

    [Header("Mana")]
    public int maxMana = 50;
    public float manaRegenPerSecond = 3f;
    public float manaRegenDelay = 0.8f;

    [Header("Poise")]
    public int maxPoise = 30;
    public float poiseRegenPerSecond = 8f;
    public float poiseRegenDelay = 1.2f;
    public float poiseBreakVulnerabilityDuration = 10f;

    public event Action<float, float> StaminaChanged;
    public event Action<float, float> ManaChanged;
    public event Action<float, float> PoiseChanged;

    public float CurrentStamina => currentStamina;
    public float CurrentMana => currentMana;
    public float CurrentPoise => currentPoise;
    public bool IsPoiseBroken => Time.time < poiseBreakWindowEndsAt;
    public int MaxStamina => Mathf.Max(1, maxStamina + bonusMaxStamina);
    public int MaxMana => Mathf.Max(1, maxMana + bonusMaxMana);
    public int MaxPoise => Mathf.Max(1, maxPoise + bonusMaxPoise);

    private float currentStamina;
    private float currentMana;
    private float currentPoise;
    private float staminaRegenBlockedUntil;
    private float manaRegenBlockedUntil;
    private float poiseRegenBlockedUntil;
    private float poiseBreakWindowEndsAt;
    private int bonusMaxStamina;
    private int bonusMaxMana;
    private int bonusMaxPoise;

    public static PlayerResources GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerResources resources = owner.GetComponent<PlayerResources>();
        if (resources == null)
        {
            resources = owner.AddComponent<PlayerResources>();
        }

        return resources;
    }

    private void Awake()
    {
        currentStamina = MaxStamina;
        currentMana = MaxMana;
        currentPoise = MaxPoise;
    }

    private void Start()
    {
        NotifyAllChanged();
    }

    private void Update()
    {
        RegenerateResources();
    }

    public bool TrySpendStamina(float amount)
    {
        amount = Mathf.Max(0f, amount);
        if (currentStamina < amount)
        {
            return false;
        }

        currentStamina = Mathf.Clamp(currentStamina - amount, 0f, MaxStamina);
        staminaRegenBlockedUntil = Time.time + Mathf.Max(0f, staminaRegenDelay);
        StaminaChanged?.Invoke(currentStamina, MaxStamina);
        return true;
    }

    public bool TrySpendMana(float amount)
    {
        amount = Mathf.Max(0f, amount);
        if (currentMana < amount)
        {
            return false;
        }

        currentMana = Mathf.Clamp(currentMana - amount, 0f, MaxMana);
        manaRegenBlockedUntil = Time.time + Mathf.Max(0f, manaRegenDelay);
        ManaChanged?.Invoke(currentMana, MaxMana);
        return true;
    }

    public bool RestoreStamina(float amount)
    {
        if (amount <= 0f || currentStamina >= MaxStamina)
        {
            return false;
        }

        currentStamina = Mathf.Clamp(currentStamina + amount, 0f, MaxStamina);
        StaminaChanged?.Invoke(currentStamina, MaxStamina);
        return true;
    }

    public bool RestoreMana(float amount)
    {
        if (amount <= 0f || currentMana >= MaxMana)
        {
            return false;
        }

        currentMana = Mathf.Clamp(currentMana + amount, 0f, MaxMana);
        ManaChanged?.Invoke(currentMana, MaxMana);
        return true;
    }

    public bool RestorePoise(float amount)
    {
        if (amount <= 0f || currentPoise >= MaxPoise)
        {
            return false;
        }

        currentPoise = Mathf.Clamp(currentPoise + amount, 0f, MaxPoise);
        PoiseChanged?.Invoke(currentPoise, MaxPoise);
        return true;
    }

    public bool ReducePoise(float amount)
    {
        amount = Mathf.Max(0f, amount);
        if (amount <= 0f)
        {
            return IsPoiseBroken;
        }

        bool wasBroken = IsPoiseBroken;
        if (wasBroken)
        {
            return true;
        }

        currentPoise = Mathf.Clamp(currentPoise - amount, 0f, MaxPoise);
        bool brokePoiseNow = !wasBroken && currentPoise <= 0f;
        if (brokePoiseNow)
        {
            poiseBreakWindowEndsAt = Time.time + Mathf.Max(0f, poiseBreakVulnerabilityDuration);
            poiseRegenBlockedUntil = 0f;
        }
        else if (!brokePoiseNow)
        {
            poiseRegenBlockedUntil = Time.time + Mathf.Max(0f, poiseRegenDelay);
        }

        PoiseChanged?.Invoke(currentPoise, MaxPoise);
        return brokePoiseNow || IsPoiseBroken;
    }

    public void RestoreAll()
    {
        currentStamina = MaxStamina;
        currentMana = MaxMana;
        currentPoise = MaxPoise;
        poiseBreakWindowEndsAt = 0f;
        NotifyAllChanged();
    }

    public void SetProgressionModifiers(int maxStaminaBonus, int maxManaBonus, int maxPoiseBonus, bool fillAddedCapacity)
    {
        int previousMaxStamina = MaxStamina;
        int previousMaxMana = MaxMana;
        int previousMaxPoise = MaxPoise;

        bonusMaxStamina = Mathf.Max(0, maxStaminaBonus);
        bonusMaxMana = Mathf.Max(0, maxManaBonus);
        bonusMaxPoise = Mathf.Max(0, maxPoiseBonus);

        if (fillAddedCapacity)
        {
            currentStamina += Mathf.Max(0, MaxStamina - previousMaxStamina);
            currentMana += Mathf.Max(0, MaxMana - previousMaxMana);
            currentPoise += Mathf.Max(0, MaxPoise - previousMaxPoise);
        }

        currentStamina = Mathf.Clamp(currentStamina, 0f, MaxStamina);
        currentMana = Mathf.Clamp(currentMana, 0f, MaxMana);
        currentPoise = Mathf.Clamp(currentPoise, 0f, MaxPoise);
        NotifyAllChanged();
    }

    public void ApplySavedResources(float savedStamina, float savedMana, float savedPoise)
    {
        currentStamina = Mathf.Clamp(savedStamina, 0f, MaxStamina);
        currentMana = Mathf.Clamp(savedMana, 0f, MaxMana);
        currentPoise = Mathf.Clamp(savedPoise, 0f, MaxPoise);
        poiseBreakWindowEndsAt = 0f;
        NotifyAllChanged();
    }

    private void RegenerateResources()
    {
        if (Time.time >= staminaRegenBlockedUntil)
        {
            Regenerate(ref currentStamina, MaxStamina, staminaRegenPerSecond, StaminaChanged);
        }

        if (Time.time >= manaRegenBlockedUntil)
        {
            Regenerate(ref currentMana, MaxMana, manaRegenPerSecond, ManaChanged);
        }

        if (Time.time >= poiseRegenBlockedUntil)
        {
            Regenerate(ref currentPoise, MaxPoise, poiseRegenPerSecond, PoiseChanged);
        }
    }

    private static void Regenerate(ref float current, float max, float amountPerSecond, Action<float, float> changed)
    {
        if (current >= max || amountPerSecond <= 0f)
        {
            return;
        }

        current = Mathf.Min(max, current + amountPerSecond * Time.deltaTime);
        changed?.Invoke(current, max);
    }

    private void NotifyAllChanged()
    {
        StaminaChanged?.Invoke(currentStamina, MaxStamina);
        ManaChanged?.Invoke(currentMana, MaxMana);
        PoiseChanged?.Invoke(currentPoise, MaxPoise);
    }
}
