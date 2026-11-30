using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FallingHazardTriggerZone : MonoBehaviour
{
    private FallingHazard hazard;

    private void Awake()
    {
        hazard = GetComponentInParent<FallingHazard>();

        Collider2D col = GetComponent<Collider2D>();
        if (!col.isTrigger)
            Debug.LogWarning($"{name}: collider should have 'Is Trigger' ticked.", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hazard != null)
            hazard.NotifyTriggerEntered(other);
    }
}
