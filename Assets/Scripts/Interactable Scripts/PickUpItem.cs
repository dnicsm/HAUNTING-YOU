using UnityEngine;

public class PickUpItem : Interactable
{
    public enum PickupType { ShieldOrb, HealthPotion, SanityPill }
    public PickupType type;
    public float restoreAmount = 25f;

    protected override void OnInteract(IPlayerTarget player)
    {
        bool used = false;

        switch (type)
        {
            case PickupType.ShieldOrb:
                used = player.AddShield(restoreAmount);
                break;
            case PickupType.HealthPotion:
                used = player.RestoreHealth(restoreAmount);
                break;
            case PickupType.SanityPill:
                used = player.RestoreSanity(restoreAmount);
                break;
        }

        if (!used)
        {
            Debug.Log($"{type} not used (already full).");
            return;
        }

        Destroy(gameObject);
    }
}
