using UnityEngine;

public class IContainer : Interactable
{
    [Header("Container Settings")]
    public string rewardItem;
    public string requiredItem;
    public bool isTrapped;
    public float trapDamage = 20f;
    public bool resetPlayerOnFail;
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
