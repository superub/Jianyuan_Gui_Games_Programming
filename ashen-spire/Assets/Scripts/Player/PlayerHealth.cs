using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 5;
    public float invulnerabilityTime = 0.8f;
    public float hurtStateDuration = 0.22f;
    public float hurtFlashDuration = 0.12f;
    public float poiseDamagePerIncomingDamage = 10f;
    public Color hurtColor = new Color(1f, 0.45f, 0.45f, 1f);

    public event Action<int, int> HealthChanged;
    public event Action Died;

    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;
    public int MaxHealth => Mathf.Max(1, maxHealth + bonusMaxHealth);
    public int Defense => defense;

    private int currentHealth;
    private bool isDead;
    private float nextDamageTime;
    private Rigidbody2D rb;
    private SpriteVisualEffects visualEffects;
    private PlayerResources playerResources;
    private PlayerCombat playerCombat;
    private int bonusMaxHealth;
    private int defense;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        visualEffects = SpriteVisualEffects.GetOrAdd(gameObject);
        playerResources = PlayerResources.GetOrAdd(gameObject);
        playerCombat = GetComponent<PlayerCombat>();
        currentHealth = MaxHealth;
        PlayerProgression.GetOrAdd(gameObject);
    }

    private void Start()
    {
        HealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    public bool TakeDamage(int damage)
    {
        if (isDead || Time.time < nextDamageTime)
        {
            return false;
        }

        int incomingDamage = Mathf.Max(1, damage);
        if (playerCombat == null)
        {
            playerCombat = GetComponent<PlayerCombat>();
        }

        if (playerCombat != null && playerCombat.TryModifyIncomingDamage(incomingDamage, out int modifiedDamage))
        {
            if (modifiedDamage <= 0)
            {
                return true;
            }

            incomingDamage = modifiedDamage;
        }

        nextDamageTime = Time.time + invulnerabilityTime;
        int finalDamage = Mathf.Max(1, incomingDamage - defense);
        currentHealth = Mathf.Max(0, currentHealth - finalDamage);
        bool shouldEnterHurt = playerResources == null
            || playerResources.ReducePoise(finalDamage * Mathf.Max(0f, poiseDamagePerIncomingDamage));
        HealthChanged?.Invoke(currentHealth, MaxHealth);

        if (shouldEnterHurt && TryGetComponent(out PlayerMovement movement))
        {
            movement.TryStartHurt(hurtStateDuration);
        }

        visualEffects?.PlayColorFlash(hurtColor, hurtFlashDuration);

        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }

    public void KillInstantly()
    {
        if (isDead)
        {
            return;
        }

        currentHealth = 0;
        HealthChanged?.Invoke(currentHealth, MaxHealth);
        Die();
    }

    public void RestoreToFull()
    {
        if (isDead)
        {
            return;
        }

        currentHealth = MaxHealth;
        HealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    public bool RestoreHealth(int amount)
    {
        if (isDead || amount <= 0 || currentHealth >= MaxHealth)
        {
            return false;
        }

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, MaxHealth);
        HealthChanged?.Invoke(currentHealth, MaxHealth);
        return true;
    }

    private void Die()
    {
        isDead = true;

        if (TryGetComponent(out PlayerMovement movement))
        {
            movement.EnterDeadState();
        }

        if (TryGetComponent(out PlayerCombat combat))
        {
            combat.enabled = false;
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        Died?.Invoke();
    }

    public void SetProgressionModifiers(int maxHealthBonus, int defenseValue, bool healToFull)
    {
        int previousMaxHealth = MaxHealth;

        bonusMaxHealth = Mathf.Max(0, maxHealthBonus);
        defense = Mathf.Max(0, defenseValue);

        int newMaxHealth = MaxHealth;
        if (healToFull)
        {
            currentHealth = newMaxHealth;
        }
        else if (newMaxHealth > previousMaxHealth)
        {
            currentHealth += newMaxHealth - previousMaxHealth;
        }

        currentHealth = Mathf.Clamp(currentHealth, 0, newMaxHealth);

        if (!isDead)
        {
            HealthChanged?.Invoke(currentHealth, newMaxHealth);
        }
    }

    public void ApplySavedHealth(int savedCurrentHealth)
    {
        isDead = false;
        currentHealth = Mathf.Clamp(savedCurrentHealth, 1, MaxHealth);

        if (rb != null)
        {
            rb.simulated = true;
        }

        if (TryGetComponent(out PlayerCombat combat))
        {
            combat.enabled = true;
        }

        HealthChanged?.Invoke(currentHealth, MaxHealth);
    }
}
