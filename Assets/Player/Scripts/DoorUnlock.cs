
using System.Collections;
using UnityEngine;
using TMPro;

public class DoorUnlock : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text interactionPrompt;
    [SerializeField] private KeyFlyToDoor keyFlyAnimation;

    [Header("Interaction")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private bool playerNearby;
    private bool isUnlocked;
    private bool isUnlocking;

    private Collider2D doorCollider;
    private SpriteRenderer doorSprite;

    private void Awake()
    {
        doorCollider = GetComponent<Collider2D>();
        doorSprite = GetComponent<SpriteRenderer>();

        if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!playerNearby || isUnlocked || isUnlocking)
            return;

        if (Input.GetKeyDown(interactKey))
        {
            TryUnlockDoor();
        }
    }

    private void TryUnlockDoor()
    {
        if (KeyInventory.Instance == null)
        {
            Debug.LogError("KeyInventory instance not found!");
            return;
        }

        // Check and deduct one key
        if (!KeyInventory.Instance.TryUseKey())
        {
            Debug.Log("You don't have a key!");

            if (interactionPrompt != null)
                interactionPrompt.text = "You need a key!";

            return;
        }

        // Prevent multiple interactions
        isUnlocking = true;

        if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(false);

        StartCoroutine(UnlockDoorSequence());
    }

    private IEnumerator UnlockDoorSequence()
    {
        // Fly the key from HUD to the door
        if (keyFlyAnimation != null)
        {
            yield return StartCoroutine(
                keyFlyAnimation.FlyKeyToPosition(transform.position)
            );
        }

        // Remove the door after the key arrives
        if (doorCollider != null)
            doorCollider.enabled = false;

        if (doorSprite != null)
            doorSprite.enabled = false;

        isUnlocked = true;
        isUnlocking = false;

        Debug.Log("Door unlocked!");
    }

    public void PlayerEnteredRange()
    {
        playerNearby = true;

        if (!isUnlocked && !isUnlocking &&
            interactionPrompt != null)
        {
            interactionPrompt.text = "Press E to Unlock";
            interactionPrompt.gameObject.SetActive(true);
        }
    }

    public void PlayerExitedRange()
    {
        playerNearby = false;

        if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(false);
    }
}
