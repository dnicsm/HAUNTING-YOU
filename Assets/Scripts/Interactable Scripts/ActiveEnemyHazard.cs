using UnityEngine;

public class ActiveEnemyHazard : MonoBehaviour
{
    // Charging (Possessed Doll, Rocking Horse) is handled by FurnitureHazard, and
    // projectiles (Flying Knife) by FlyingObject / ProjectileDamage in Assets/Player/Scripts.
    // Values are pinned so objects already set up in scenes keep their type.
    public enum EntityType { FireplacePush = 0, BoilingWater = 2, Candelabra = 5 }
    public EntityType entityType;

    [Header("Stats")]
    public float damage = 25f;
    public float pushForce = 10f;
    public bool breaksShieldOnHit = false;
    public bool isFireHazard = false;
    public Transform targetPlayer;

    [Header("Behaviour")]
    public bool damageOnlyWhenActive = true;

    private bool isActive = false;

    public bool IsAvailable => !isActive;

    public void ActivateHazard(Transform player)
    {
        if (isActive) return;

        targetPlayer = player;
        isActive = true;
        AudioManager.Play(Sfx.ActiveEnemyHazard, transform.position);

        if (entityType == EntityType.Candelabra)
            transform.Rotate(0f, 0f, 90f);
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
    }
}
