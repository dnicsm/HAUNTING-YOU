using UnityEngine;

public class IContainer : Interactable
{
    [Header("Container Settings")]
    public string rewardItem;          // e.g., "Lamp", "Kitchen Key", "Bedroom Key"
    public string requiredItem;        // Leave blank unless needed (e.g., "Dirty Gloves")
    public bool isTrapped;             // True for trapped Living Hall drawers
    public float trapDamage = 20f;
    public bool resetPlayerOnFail;     // True for Poisonous Food without gloves
    public Transform failTeleportPoint;

    private bool isSearched = false;

    protected override void OnInteract(IPlayerTarget player)
    {
        if (isSearched)
        {
            Debug.Log("Already searched.");
            return;
        }

        if (!string.IsNullOrEmpty(requiredItem) && !player.HasItem(requiredItem))
        {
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
            return;
        }

        if (!string.IsNullOrEmpty(rewardItem))
        {
            player.AddItem(rewardItem);
        }
    }
}