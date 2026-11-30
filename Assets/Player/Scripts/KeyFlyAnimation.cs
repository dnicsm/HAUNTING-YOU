
using UnityEngine;
using DG.Tweening;

public class KeyFlyAnimation : MonoBehaviour
{
    [Header("Pop Animation")]
    [SerializeField] private float popHeight = 0.6f;
    [SerializeField] private float popDuration = 0.25f;

    [Header("Fly Animation")]
    [SerializeField] private float flyDuration = 0.7f;
    [SerializeField] private float endScale = 0.35f;

    private Camera mainCamera;
    private Sequence keySequence;
    private bool hasStarted;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    public void Play(Vector3 worldStartPosition)
    {
        if (hasStarted)
            return;

        hasStarted = true;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogWarning("KeyFlyAnimation: Main Camera not found.", this);
            FinishWithoutAnimation();
            return;
        }

        if (KeyHUDReferences.Instance == null ||
            KeyHUDReferences.Instance.KeyTarget == null)
        {
            Debug.LogWarning("KeyFlyAnimation: Key HUD target is not assigned.", this);
            FinishWithoutAnimation();
            return;
        }

        transform.position = worldStartPosition;

        Vector3 popPosition = worldStartPosition +
                              Vector3.up * popHeight;

        Vector3 targetScreenPosition =
            RectTransformUtility.WorldToScreenPoint(
                GetCanvasCamera(KeyHUDReferences.Instance.KeyTarget),
                KeyHUDReferences.Instance.KeyTarget.position
            );

        float cameraDistance = Mathf.Abs(
            mainCamera.transform.position.z - worldStartPosition.z
        );

        Vector3 targetWorldPosition = mainCamera.ScreenToWorldPoint(
            new Vector3(
                targetScreenPosition.x,
                targetScreenPosition.y,
                cameraDistance
            )
        );

        targetWorldPosition.z = worldStartPosition.z;

        Vector3 originalScale = transform.localScale;

        keySequence?.Kill();

        keySequence = DOTween.Sequence();

        keySequence.Append(
            transform.DOMove(popPosition, popDuration)
                .SetEase(Ease.OutBack)
        );

        keySequence.Join(
            transform.DOScale(originalScale * 1.25f, popDuration)
                .SetEase(Ease.OutBack)
        );

        keySequence.Append(
            transform.DOMove(targetWorldPosition, flyDuration)
                .SetEase(Ease.InCubic)
        );

        keySequence.Join(
            transform.DOScale(originalScale * endScale, flyDuration)
                .SetEase(Ease.InCubic)
        );

        keySequence.OnComplete(() =>
        {
            if (KeyInventory.Instance != null)
                KeyInventory.Instance.AddKey();

            Destroy(gameObject);
        });
    }

    private Camera GetCanvasCamera(RectTransform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();

        if (canvas == null)
            return null;

        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera;
    }

    private void FinishWithoutAnimation()
    {
        if (KeyInventory.Instance != null)
            KeyInventory.Instance.AddKey();

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        keySequence?.Kill();
    }
}
