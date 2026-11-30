
using UnityEngine;
using DG.Tweening;

public class PlayerHurtEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private SpriteRenderer[] spriteRenderers;

    [Header("Flash Settings")]
    [SerializeField] private Color hurtColor = Color.red;
    [SerializeField] private float flashDuration = 0.1f;
    [SerializeField] private int flashCount = 2;

    private Color[] originalColors;
    private Sequence flashSequence;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponentInParent<PlayerHealth>();

        if (spriteRenderers == null || spriteRenderers.Length == 0)
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        originalColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                originalColors[i] = spriteRenderers[i].color;
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnHurt += FlashRed;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnHurt -= FlashRed;

        flashSequence?.Kill();
        RestoreOriginalColors();
    }

    public void FlashRed()
    {
        flashSequence?.Kill();

        RestoreOriginalColors();

        flashSequence = DOTween.Sequence();

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer sprite = spriteRenderers[i];

            if (sprite == null)
                continue;

            sprite.DOKill();

            sprite.color = originalColors[i];

            flashSequence.Join(
                sprite.DOColor(hurtColor, flashDuration)
                    .SetLoops(flashCount * 2, LoopType.Yoyo)
            );
        }

        flashSequence.SetUpdate(UpdateType.Normal);
    }

    private void RestoreOriginalColors()
    {
        if (spriteRenderers == null || originalColors == null)
            return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                spriteRenderers[i].color = originalColors[i];
        }
    }

    private void OnDestroy()
    {
        flashSequence?.Kill();
    }
}
