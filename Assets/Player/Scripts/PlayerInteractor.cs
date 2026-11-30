
using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private LayerMask interactableLayers;

    [Header("Player")]
    [SerializeField] private PlayerController playerController;

    private CabinetInteractable currentCabinet;

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        FindNearestCabinet();

        if (Input.GetKeyDown(KeyCode.E) &&
            currentCabinet != null)
        {
            if (playerController != null &&
                playerController.IsBusy)
                return;

            currentCabinet.Interact(transform);
        }
    }

    private void FindNearestCabinet()
    {
        Collider2D[] nearby = Physics2D.OverlapCircleAll(
            transform.position,
            interactionRange,
            interactableLayers
        );

        CabinetInteractable closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider2D col in nearby)
        {
            CabinetInteractable cabinet =
                col.GetComponentInParent<CabinetInteractable>();

            if (cabinet == null || cabinet.IsOpened)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                col.ClosestPoint(transform.position)
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = cabinet;
            }
        }

        if (currentCabinet != closest)
        {
            if (currentCabinet != null)
                currentCabinet.HidePrompt();

            currentCabinet = closest;

            if (currentCabinet != null)
                currentCabinet.ShowPrompt();
        }
    }

    private void OnDisable()
    {
        if (currentCabinet != null)
            currentCabinet.HidePrompt();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}
