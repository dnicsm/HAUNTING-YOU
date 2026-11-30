
using UnityEngine;

public class DoorDetection : MonoBehaviour
{
    [SerializeField] private DoorUnlock door;

    private void Awake()
    {
        if (door == null)
            door = GetComponentInParent<DoorUnlock>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            door.PlayerEnteredRange();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            door.PlayerExitedRange();
        }
    }
}
