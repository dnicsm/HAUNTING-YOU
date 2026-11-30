
using System.Collections;
using UnityEngine;

public class KeyFlyToDoor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform keyHUDTarget;
    [SerializeField] private GameObject flyingKeyPrefab;

    [Header("Animation")]
    [SerializeField] private float flyDuration = 0.7f;
    [SerializeField] private float popScale = 1.3f;
    [SerializeField] private float keyScale = 1f;
    [SerializeField] private float keyZPosition = 0f;

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    public IEnumerator FlyKeyToPosition(Vector3 doorPosition)
    {
        if (keyHUDTarget == null || flyingKeyPrefab == null)
        {
            Debug.LogError("KeyFlyToDoor is missing references!");
            yield break;
        }

        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not found!");
            yield break;
        }

        // Get the HUD key's screen position
        Vector3 startScreenPosition =
            RectTransformUtility.WorldToScreenPoint(
                keyHUDTarget.GetComponentInParent<Canvas>().renderMode
                    == RenderMode.ScreenSpaceOverlay
                    ? null
                    : keyHUDTarget.GetComponentInParent<Canvas>().worldCamera,
                keyHUDTarget.position
            );

        // Convert HUD screen position into world position
        startScreenPosition.z = Mathf.Abs(
            mainCamera.transform.position.z - keyZPosition
        );

        Vector3 startWorldPosition =
            mainCamera.ScreenToWorldPoint(startScreenPosition);

        startWorldPosition.z = keyZPosition;

        // Create the flying key
        GameObject flyingKey = Instantiate(
            flyingKeyPrefab,
            startWorldPosition,
            Quaternion.identity
        );

        flyingKey.transform.localScale =
            flyingKeyPrefab.transform.localScale * keyScale;

        Vector3 originalScale = flyingKey.transform.localScale;

        // Start position and target position
        Vector3 targetPosition = doorPosition;
        targetPosition.z = keyZPosition;

        float timer = 0f;

        while (timer < flyDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / flyDuration);

            // Smooth movement toward door
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            flyingKey.transform.position = Vector3.Lerp(
                startWorldPosition,
                targetPosition,
                smoothT
            );

            // Slightly enlarge the key while flying
            float scale = Mathf.Lerp(1f, popScale, t);

            flyingKey.transform.localScale =
                originalScale * scale;

            yield return null;
        }

        // Snap to the door position
        flyingKey.transform.position = targetPosition;

        Destroy(flyingKey);
    }
}
