using UnityEngine;

public class Container : Interactable
{
    [Header("Container Settings")]
    public string rewardItem;
    public string requiredItem;
    public bool isTrapped;
    public float trapDamage = 20f;
    public bool resetPlayerOnFail;
    public Transform failTeleportPoint;

    [Header("Behaviour")]
    public float failCooldown = 1.5f;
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

        if (!string.IsNullOrEmpty(requiredItem) && !player.HasItem(requiredItem))
        {
            if (Time.time < lastFailTime + failCooldown)
                return;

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
