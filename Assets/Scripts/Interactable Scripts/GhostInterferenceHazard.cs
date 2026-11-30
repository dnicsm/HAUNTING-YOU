using UnityEngine;

public class GhostInterferenceHazard : MonoBehaviour
{
    // The Wardrobe's thrown object is handled by CabinetInteractable in Assets/Player/Scripts.
    public enum InterferenceType { HangingLamp, SlammingDoor, VanityMirror, Wardrobe, JackInTheBox }
    public InterferenceType type;

    [Header("Effects")]
    public float sanityDrain = 15f;
    public bool breaksShield = false;
    public Light targetLight;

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
        AudioManager.Play(Sfx.GhostHaunt, transform.position);

        Debug.Log($"[JumpScare] {type} activated!");

        if (targetLight != null) targetLight.intensity *= 0.2f;

        if (player != null)
        {
            player.ModifySanity(-sanityDrain);
            if (breaksShield) player.BreakShield();
        }
    }
}
