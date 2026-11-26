using UnityEngine;

public class ActiveEnemyHazard : MonoBehaviour
{
    public enum EntityType { FireplacePush, FlyingKnife, BoilingWater, PossessedDoll, RockingHorse, Candelabra }
    public EntityType entityType;

    [Header("Stats")]
    public float speed = 6f;
    public float damage = 25f;
    public float pushForce = 10f;
    public bool breaksShieldOnHit = false;
    public bool isFireHazard = false;
    public Transform targetPlayer;

    [Header("Behaviour")]
    public bool damageOnlyWhenActive = true;

    private bool isActive = false;
    private Vector2 chargeDirection = Vector2.left;

    public bool IsAvailable => !isActive;

    public void ActivateHazard(Transform player)
    {
        if (isActive) return;

        targetPlayer = player;
        isActive = true;

        if (entityType == EntityType.Candelabra)
            transform.Rotate(0f, 0f, 90f);

        if (entityType == EntityType.RockingHorse && targetPlayer != null)
            chargeDirection = ((Vector2)targetPlayer.position - (Vector2)transform.position).normalized;
    }

    void Update()
    {
        if (!isActive || targetPlayer == null) return;

        switch (entityType)
        {
            case EntityType.FlyingKnife:
            case EntityType.PossessedDoll:
                transform.position = Vector2.MoveTowards(
                    transform.position,
                    targetPlayer.position,
                    speed * Time.deltaTime);
                break;

            case EntityType.RockingHorse:
                transform.position += (Vector3)(chargeDirection * speed * Time.deltaTime);
                break;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (damageOnlyWhenActive && !isActive) return;

        IPlayerTarget player = other.GetComponentInParent<IPlayerTarget>();
        if (player == null) return;

        if (breaksShieldOnHit) player.BreakShield();

        if (entityType == EntityType.FireplacePush)
        {
            Vector2 awayDir = ((Vector2)other.transform.position - (Vector2)transform.position).normalized;
            player.ApplyPush(awayDir * pushForce);
            player.TakeDamage(damage, bypassShield: false, isFire: true);
            return;
        }

        player.TakeDamage(damage, bypassShield: false, isFire: isFireHazard);

        if (entityType == EntityType.FlyingKnife) Destroy(gameObject);
    }
}
