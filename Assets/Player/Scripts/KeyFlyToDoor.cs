
using UnityEngine;
using DG.Tweening;
using System;

public class KeyFlyToDoor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform keyHUDTarget;
    [SerializeField] private GameObject flyingKeyPrefab;

    [Header("Animation")]
    [SerializeField] private float flyDuration = 0.7f;
    [SerializeField] private float startScale = 0.7f;
    // [SerializeField] private float endScale = 0.25f;

    private Camera mainCamera;
    private Tween activeTween;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (keyHUDTarget == null &&
            KeyHUDReferences.Instance != null)
        {
            keyHUDTarget = KeyHUDReferences.Instance.KeyTarget;
        }
    }

    public void FlyKeyToPosition(Vector3 doorPosition, Action onComplete)
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (keyHUDTarget == null &&
            KeyHUDReferences.Instance != null)
        {
            keyHUDTarget = KeyHUDReferences.Instance.KeyTarget;
        }

        if (mainCamera == null ||
            keyHUDTarget == null ||
            flyingKeyPrefab == null)
        {
            Debug.LogWarning("KeyFlyToDoor is missing a required reference.", this);
            onComplete?.Invoke();
            return;
        }

        Camera canvasCamera = null;
        Canvas canvas = keyHUDTarget.GetComponentInParent<Canvas>();

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            canvasCamera = canvas.worldCamera;
        }

        Vector2 screenPosition =
            RectTransformUtility.WorldToScreenPoint(
                canvasCamera,
                keyHUDTarget.position
            );

        float cameraDistance = Mathf.Abs(
            mainCamera.transform.position.z - doorPosition.z
        );

        Vector3 startWorldPosition = mainCamera.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                cameraDistance
            )
        );

        startWorldPosition.z = doorPosition.z;
        doorPosition.z = startWorldPosition.z;

        GameObject flyingKey = Instantiate(
            flyingKeyPrefab,
            startWorldPosition,
            Quaternion.identity
        );

        flyingKey.transform.localScale *= startScale;

        activeTween?.Kill();

        activeTween = flyingKey.transform
            .DOMove(doorPosition, flyDuration)
            .SetEase(Ease.InCubic)
            .OnComplete(() =>
            {
                onComplete?.Invoke();
                Destroy(flyingKey);
            });
    }
}
