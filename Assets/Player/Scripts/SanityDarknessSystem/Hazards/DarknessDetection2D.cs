using UnityEngine;

public class DarknessDetection2D : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        SanitySystem sanity =
            other.GetComponentInParent<SanitySystem>();

        if (sanity != null)
        {
            sanity.isInDarkness = true;
            Debug.Log("Player entered darkness.");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        SanitySystem sanity =
            other.GetComponentInParent<SanitySystem>();

        if (sanity != null)
        {
            sanity.isInDarkness = false;
            Debug.Log("Player left darkness.");
        }
    }
}
