using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class GhostUIDisruptor : MonoBehaviour
{
    [Header("UI Targets")]
    public RectTransform healthBar;
    public RectTransform sanityBar;
    public CanvasGroup healthGroup;
    public CanvasGroup sanityGroup;
    public Text sanityText;

    private Vector2 origHealthPos;
    private Vector2 origSanityPos;
    private Vector3 origHealthScale;
    private Vector3 origSanityScale;
    private Sequence activeSequence;

    private string cachedSanityText;
    private bool isDisrupting;

    void Awake()
    {
        if (healthBar)
        {
            origHealthPos = healthBar.anchoredPosition;
            origHealthScale = healthBar.localScale;
        }
        if (sanityBar)
        {
            origSanityPos = sanityBar.anchoredPosition;
            origSanityScale = sanityBar.localScale;
        }
        if (sanityText)
            cachedSanityText = sanityText.text;
    }

    public void SetSanityText(string value)
    {
        cachedSanityText = value;
        if (!isDisrupting && sanityText)
            sanityText.text = value;
    }

    public void TriggerUIDisruption(float duration = 3f)
    {
        if (!isDisrupting && sanityText)
            cachedSanityText = sanityText.text;

        activeSequence?.Kill();
        ResetUI();
        isDisrupting = true;

        activeSequence = DOTween.Sequence();

        if (healthBar)
        {
            activeSequence.Join(healthBar.DOShakeAnchorPos(duration, strength: 18f, vibrato: 25));
            activeSequence.Join(healthBar.DOScale(new Vector3(1.25f, 0.7f, 1f), duration * 0.5f)
                .SetLoops(2, LoopType.Yoyo));
        }

        if (sanityBar)
        {
            activeSequence.Join(sanityBar.DOShakeAnchorPos(duration, strength: 22f, vibrato: 30));
            activeSequence.Join(sanityBar.DOScale(new Vector3(0.75f, 1.3f, 1f), duration * 0.5f)
                .SetLoops(2, LoopType.Yoyo));
        }

        if (healthGroup)
        {
            activeSequence.Join(healthGroup.DOFade(0f, 0.08f)
                .SetLoops(Mathf.Max(2, Mathf.FloorToInt(duration / 0.08f)), LoopType.Yoyo));
        }

        if (sanityGroup)
        {
            activeSequence.Join(sanityGroup.DOFade(0.15f, 0.1f)
                .SetLoops(Mathf.Max(2, Mathf.FloorToInt(duration / 0.1f)), LoopType.Yoyo));
        }

        if (sanityText)
        {
            activeSequence.Join(sanityText.DOText("CORRUPTED_MIND", duration, scrambleMode: ScrambleMode.All));
        }

        activeSequence.OnComplete(ResetUI);
    }

    public void ResetUI()
    {
        isDisrupting = false;

        if (healthBar)
        {
            healthBar.DOKill();
            healthBar.anchoredPosition = origHealthPos;
            healthBar.localScale = origHealthScale;
        }

        if (sanityBar)
        {
            sanityBar.DOKill();
            sanityBar.anchoredPosition = origSanityPos;
            sanityBar.localScale = origSanityScale;
        }

        if (healthGroup)
        {
            healthGroup.DOKill();
            healthGroup.alpha = 1f;
        }

        if (sanityGroup)
        {
            sanityGroup.DOKill();
            sanityGroup.alpha = 1f;
        }

        if (sanityText)
        {
            sanityText.DOKill();
            if (cachedSanityText != null)
                sanityText.text = cachedSanityText;
        }
    }

    void OnDestroy()
    {
        activeSequence?.Kill();
    }
}
