
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float defaultNormalDamage = 25f;

    [Header("Shield Reference")]
    [SerializeField] private PlayerOrbShield playerOrbShield;

    [field: SerializeField]
    public float CurrentHealth { get; private set; }

    public float MaxHealth => maxHealth;

    public bool IsDead => CurrentHealth <= 0f;

    public event Action OnHurt;
    public event Action OnDied;

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (playerOrbShield == null)
            playerOrbShield = GetComponent<PlayerOrbShield>();
    }

    public void TakeDamage(float amount = -1f)
    {
        if (IsDead)
            return;

        float damage = amount < 0f
            ? defaultNormalDamage
            : amount;

        if (damage <= 0f)
            return;

        // Shield orbs absorb the hit before HP.
        if (playerOrbShield != null &&
            playerOrbShield.CurrentShield > 0)
        {
            playerOrbShield.UseShield(1);

            Debug.Log("Shield absorbed the damage!");

            return;
        }

        // No shield available: damage HP.
        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);

        OnHurt?.Invoke();

        if (CurrentHealth <= 0f)
        {
            Die();
        }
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

    public void Die()
    {
        if (IsDead)
            return;

        CurrentHealth = 0f;
        OnDied?.Invoke();
    }
}
