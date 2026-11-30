using UnityEngine;

// Renamed from IContainer (it's a class, not an interface).
// In the Unity Project window, rename IContainer.cs to Container.cs so the .meta/GUID
// (and existing scene references) are kept, then replace its contents with this file.
public class Container : Interactable
{
    [Header("Container Settings")]
    public string rewardItem;          // e.g., "Lamp", "Kitchen Key", "Bedroom Key"
    public string requiredItem;        // Leave blank unless needed (e.g., "Dirty Gloves")
    public bool isTrapped;             // True for trapped Living Hall drawers
    public float trapDamage = 20f;
    public bool resetPlayerOnFail;     // True for Poisonous Food without gloves
    public Transform failTeleportPoint;

    [Header("Behaviour")]
    [Tooltip("Seconds before a failed attempt (missing item) can hurt the player again.")]
    public float failCooldown = 1.5f;
    [Tooltip("If true, a trapped container still gives its reward after springing the trap.")]
    public bool trapStillGivesReward = true;

    private bool isSearched = false;
    private float lastFailTime = -999f;

    protected override void OnInteract(IPlayerTarget player)
    {
        if (isSearched)
        {
            Debug.Log("Already searched.");
            return;
        }

        // Check if a specific item is needed (e.g., Dirty Gloves for Poisonous Food)
        if (!string.IsNullOrEmpty(requiredItem) && !player.HasItem(requiredItem))
        {
            if (Time.time < lastFailTime + failCooldown)
                return; // no spam-damage from mashing E

            lastFailTime = Time.time;
            Debug.Log($"Failed! Missing: {requiredItem}");
            player.TakeDamage(trapDamage, true);
            if (resetPlayerOnFail && failTeleportPoint != null)
                player.TeleportTo(failTeleportPoint.position);
            return;
        }

        isSearched = true;

        if (isTrapped)
        {
            Debug.Log("It's a trap!");
            player.TakeDamage(trapDamage);
            if (!trapStillGivesReward) return;
        }

        if (!string.IsNullOrEmpty(rewardItem))
        {
            player.AddItem(rewardItem);
        }
    }
}
