using UnityEngine;

public class GhostInterferenceHazard : MonoBehaviour
{
    public enum InterferenceType { HangingLamp, SlammingDoor, VanityMirror, Wardrobe, JackInTheBox }
    public InterferenceType type;

    [Header("Effects")]
    public float sanityDrain = 15f;
    public bool breaksShield = false;
    public Light targetLight;
    public GameObject projectilePrefab;

    private bool triggered = false;

    public bool IsAvailable => !triggered;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;

        IPlayerTarget player = other.GetComponentInParent<IPlayerTarget>();
        if (player != null)
            TriggerHaunt(player);
    }

    public void TriggerHaunt(IPlayerTarget player = null)
    {
        if (triggered) return;
        triggered = true;

        Debug.Log($"[JumpScare] {type} activated!");

        if (targetLight != null) targetLight.intensity *= 0.2f;

        if (type == InterferenceType.Wardrobe && projectilePrefab != null)
        {
            Instantiate(projectilePrefab, transform.position + transform.up * -0.5f, Quaternion.identity);
        }

        if (player != null)
        {
            player.ModifySanity(-sanityDrain);
            if (breaksShield) player.BreakShield();
        }
    }
}
