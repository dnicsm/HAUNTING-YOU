
using UnityEngine;

public class ProjectileDamage : MonoBehaviour
{
    [Header("Damage Settings")]
    [SerializeField] private int damageAmount = 1;

    private bool hasHit;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit)
            return;

        if (!other.CompareTag("Player"))
            return;

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.LogWarning("PlayerHealth script not found!");
            return;
        }

        hasHit = true;

        playerHealth.TakeDamage(damageAmount);

        Destroy(gameObject);
    }
}
