using UnityEngine;

public class GhostSanityHazard : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        SanitySystem sanity =
            other.GetComponentInParent<SanitySystem>();

        if (sanity != null)
        {
            sanity.ghostNearby = true;
            Debug.Log("Ghost is nearby!");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        SanitySystem sanity =
            other.GetComponentInParent<SanitySystem>();

        if (sanity != null)
        {
            sanity.ghostNearby = false;
            Debug.Log("Ghost is no longer nearby.");
        }
    }
}
