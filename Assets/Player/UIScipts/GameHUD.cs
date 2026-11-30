
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    [Header("HUD Bars")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Image sanityFill;
    [SerializeField] private Image staminaFill;

    [Header("Shield Slots")]
    [SerializeField] private Image[] shieldSlots = new Image[5];
    [SerializeField] private Sprite filledShieldSprite;

    [Header("Shield Animation")]
    [SerializeField] private float shieldFadeDuration = 0.2f;

    [Header("Key Counter")]
    [SerializeField] private TMP_Text keyCountText;
    [SerializeField] private RectTransform keyCounterTransform;

    [Header("Animation")]
    [SerializeField] private float barAnimationDuration = 0.2f;
    [SerializeField] private float keyPunchScale = 1.2f;
    [SerializeField] private float keyPunchDuration = 0.25f;

    private Tween healthTween;
    private Tween sanityTween;
    private Tween staminaTween;
    private Tween keyPunchTween;

    private Tween[] shieldTweens = new Tween[5];

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void SetHealth(float current, float maximum)
    {
        AnimateFill(healthFill, current, maximum, ref healthTween);
    }

    public void SetSanity(float current, float maximum)
    {
        AnimateFill(sanityFill, current, maximum, ref sanityTween);
    }

    public void SetStamina(float current, float maximum)
    {
        AnimateFill(staminaFill, current, maximum, ref staminaTween);
    }

    private void AnimateFill(
        Image fill,
        float current,
        float maximum,
        ref Tween activeTween)
    {
        if (fill == null)
            return;

        float target = maximum > 0f
            ? Mathf.Clamp01(current / maximum)
            : 0f;

        activeTween?.Kill();

        activeTween = fill
            .DOFillAmount(target, barAnimationDuration)
            .SetEase(Ease.OutQuad);
    }

    public void SetShield(int current, int maximum)
    {
        if (shieldSlots == null)
            return;

        for (int i = 0; i < shieldSlots.Length; i++)
        {
            Image slot = shieldSlots[i];

            if (slot == null)
                continue;

            bool isFilled = i < current && i < maximum;

            shieldTweens[i]?.Kill();

            slot.sprite = filledShieldSprite;

            Color targetColor = slot.color;
            targetColor.a = isFilled ? 1f : 0f;

            shieldTweens[i] = slot
                .DOFade(targetColor.a, shieldFadeDuration)
                .SetEase(Ease.OutQuad);
        }
    }

    public void SetKeyCount(int amount, bool animate = true)
    {
        if (keyCountText != null)
            keyCountText.text = amount.ToString();

        if (!animate || keyCounterTransform == null)
            return;

        keyPunchTween?.Kill();

        keyCounterTransform.localScale = Vector3.one;

        keyPunchTween = keyCounterTransform
            .DOPunchScale(
                Vector3.one * (keyPunchScale - 1f),
                keyPunchDuration,
                8,
                0.8f
            );
    }

    private void OnDestroy()
    {
        healthTween?.Kill();
        sanityTween?.Kill();
        staminaTween?.Kill();
        keyPunchTween?.Kill();

        for (int i = 0; i < shieldTweens.Length; i++)
            shieldTweens[i]?.Kill();

        if (Instance == this)
            Instance = null;
    }
}
