using UnityEngine;

public class StickyMud : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player != null)
        {
            player.SetStickyMud(true);
            AudioManager.Play(Sfx.StickyMudEnter, player.transform.position);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player != null)
            player.SetStickyMud(false);
    }
}
