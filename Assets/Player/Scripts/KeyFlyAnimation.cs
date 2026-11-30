
using System.Collections;
using UnityEngine;

public class KeyFlyAnimation : MonoBehaviour
{
    [Header("HUD Target")]
    [SerializeField] private RectTransform keyHUDTarget;

    [Header("Animation")]
    [SerializeField] private float popHeight = 0.6f;
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float flyDuration = 0.7f;

    private Camera mainCamera;
    private Canvas canvas;

    private void Awake()
    {
        mainCamera = Camera.main;
        canvas = keyHUDTarget.GetComponentInParent<Canvas>();
    }

    public void Play(Vector3 worldStartPosition)
    {
        StartCoroutine(AnimateKey(worldStartPosition));
    }

    private IEnumerator AnimateKey(Vector3 startPosition)
    {
        Vector3 popTarget = startPosition +
                            Vector3.up * popHeight;

        float timer = 0f;

        while (timer < popDuration)
        {
            timer += Time.deltaTime;

            transform.position = Vector3.Lerp(
                startPosition,
                popTarget,
                Mathf.Clamp01(timer / popDuration)
            );

            yield return null;
        }

        transform.position = popTarget;

        Vector3 startScreen =
            mainCamera.WorldToScreenPoint(transform.position);

        Vector3 targetScreen =
            RectTransformUtility.WorldToScreenPoint(
                canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : canvas.worldCamera,
                keyHUDTarget.position
            );

        float flyTimer = 0f;

        while (flyTimer < flyDuration)
        {
            flyTimer += Time.deltaTime;

            float t = Mathf.Clamp01(flyTimer / flyDuration);

            Vector3 screenPosition = Vector3.Lerp(
                startScreen,
                targetScreen,
                t
            );

            Vector3 worldPosition =
                mainCamera.ScreenToWorldPoint(
                    new Vector3(
                        screenPosition.x,
                        screenPosition.y,
                        Mathf.Abs(mainCamera.transform.position.z -
                                  transform.position.z)
                    )
                );

            transform.position = worldPosition;

            yield return null;
        }

        KeyInventory.Instance.AddKey();

        Destroy(gameObject);
    }
}
