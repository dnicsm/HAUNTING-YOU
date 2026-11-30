using UnityEngine;

public class TrapHazard : MonoBehaviour
{
    // Mud is handled by StickyMud in Assets/Player/Scripts.
    // Values are pinned so objects already set up in scenes keep their behaviour.
    public enum HazardBehavior { StandardDamage = 0, ShatterGlass = 2, CollapseFloor = 3 }
    public HazardBehavior behavior;

    [Header("Damage & Effects")]
    public float damage = 15f;
    public float continuousDamagePerSec = 5f;
    public bool isFireHazard = false;
    public Transform respawnPoint;

    private bool isTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        IPlayerTarget player = other.GetComponentInParent<IPlayerTarget>();
        if (player == null) return;

        AudioManager.Play(Sfx.TrapSnap, transform.position);

        switch (behavior)
        {
            case HazardBehavior.StandardDamage:
                player.TakeDamage(damage, bypassShield: false, isFire: isFireHazard);
                transform.Rotate(0f, 0f, -45f);
                break;

            case HazardBehavior.ShatterGlass:
                if (player.IsAirborne) break;
                if (!isTriggered)
                {
                    isTriggered = true;
                    Debug.Log("Glassware shattered into permanent damage zone!");
                }
                player.TakeDamage(damage);
                break;

            case HazardBehavior.CollapseFloor:
                player.BreakShield();
                if (respawnPoint != null) player.TeleportTo(respawnPoint.position);
                gameObject.SetActive(false);
                break;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (behavior != HazardBehavior.ShatterGlass || !isTriggered) return;

        IPlayerTarget player = other.GetComponentInParent<IPlayerTarget>();
        if (player == null || player.IsAirborne) return;

        player.TakeContinuousDamage(continuousDamagePerSec * Time.deltaTime);
    }
}
