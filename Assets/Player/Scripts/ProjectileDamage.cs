using UnityEngine;

public class ProjectileDamage : MonoBehaviour
{
    [Header("Damage Settings")]
    [SerializeField] private int damageAmount = 1;

    private bool hasHit;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryHit(collision.collider);
    }

    private void TryHit(Collider2D other)
    {
        if (hasHit)
            return;

        if (!other.CompareTag("Player"))
            return;

        IPlayerTarget target = other.GetComponentInParent<IPlayerTarget>();
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (target == null && playerHealth == null)
        {
            Debug.LogWarning("PlayerHealth script not found!");
            return;
        }

        if (target != null && target.IsInvulnerable)
            return;

        hasHit = true;

        if (target != null)
            target.TakeDamage(damageAmount);
        else
            playerHealth.TakeDamage(damageAmount);

        Destroy(gameObject);
    }
}
