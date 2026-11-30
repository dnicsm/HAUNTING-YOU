using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float defaultNormalDamage = 25f;
    [SerializeField] private float damageMultiplier = 1.5f;

    [Header("Shield Reference")]
    [SerializeField] private PlayerOrbShield playerOrbShield;

    [field: SerializeField]
    public float CurrentHealth { get; private set; }

    public float MaxHealth => maxHealth;

    public bool IsDead => CurrentHealth <= 0f;

    public event Action OnHurt;
    public event Action OnDied;
    public event Action OnRevived;

    private float invulnerableUntil;
    public bool IsTemporarilyInvulnerable => Time.time < invulnerableUntil;

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        defaultNormalDamage = Mathf.Max(0f, defaultNormalDamage);
    }

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (playerOrbShield == null)
            playerOrbShield = GetComponent<PlayerOrbShield>();
    }

    public void TakeDamage(float amount = -1f)
    {
        if (IsDead || IsTemporarilyInvulnerable)
            return;

        float damage = amount < 0f
            ? defaultNormalDamage
            : amount;

        if (damage <= 0f)
            return;

        damage *= damageMultiplier;

        if (playerOrbShield != null &&
            playerOrbShield.CurrentShield > 0)
        {
            playerOrbShield.UseShield(1);
            return;
        }

        if (LoseHealth(damage))
            OnHurt?.Invoke();
    }

    public void TakeFireDamage(float amount = -1f)
    {
        TakeDamage(amount);
    }

    public void TakeSanityDamageOverTime(float amount)
    {
        if (IsDead || IsTemporarilyInvulnerable || amount <= 0f)
            return;

        LoseHealth(amount);
    }

    private bool LoseHealth(float amount)
    {
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        if (CurrentHealth <= 0f)
        {
            Die();
            return false;
        }

        return true;
    }

    public void RestoreHealth(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        CurrentHealth = Mathf.Min(
            CurrentHealth + amount,
            maxHealth
        );
    }

    public void Revive(float invulnerableSeconds = 0f)
    {
        CurrentHealth = maxHealth;
        diedFired = false;
        invulnerableUntil = Time.time + Mathf.Max(0f, invulnerableSeconds);
        OnRevived?.Invoke();
    }

    public void Die()
    {
        if (diedFired)
            return;

        diedFired = true;
        CurrentHealth = 0f;
        OnDied?.Invoke();
    }

    private bool diedFired;
}
