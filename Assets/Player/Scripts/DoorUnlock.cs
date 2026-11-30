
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
        if (isUnlocking || isUnlocked)
            return;

        if (KeyInventory.Instance == null)
        {
            Debug.LogError("KeyInventory instance not found!");
            return;
        }

        if (KeyInventory.Instance.KeyCount <= 0)
        {
            Debug.Log("You don't have a key!");
            AudioManager.Play(Sfx.DoorLocked, transform.position);

            if (interactionPrompt != null)
                interactionPrompt.text = "You need a key!";

            return;
        }

        isUnlocking = true;

        if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(false);

        if (!KeyInventory.Instance.TryUseKey())
        {
            isUnlocking = false;
            return;
        }

        if (keyFlyAnimation == null)
        {
            FinishUnlock();
            return;
        }

        AudioManager.Play(Sfx.KeyFlyToDoor);

        keyFlyAnimation.FlyKeyToPosition(
            transform.position,
            FinishUnlock
        );
    }

    private void FinishUnlock()
    {
        if (doorCollider != null)
            doorCollider.enabled = false;

        if (doorSprite != null)
            doorSprite.enabled = false;

        isUnlocked = true;
        isUnlocking = false;
        AudioManager.Play(Sfx.DoorUnlock, transform.position);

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
