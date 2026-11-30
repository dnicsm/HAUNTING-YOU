using DG.Tweening;
using UnityEngine;

public static class UITweens
{
    public const float PanelDuration = 0.25f;

    public static Sequence ShowPanel(CanvasGroup group, float slide = 30f)
    {
        if (group == null) return null;

        RectTransform rect = (RectTransform)group.transform;
        group.DOKill();
        rect.DOKill();

        group.gameObject.SetActive(true);
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = true;

        Vector2 target = rect.anchoredPosition;
        rect.anchoredPosition = target - new Vector2(0f, slide);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetTarget(group);
        seq.Join(group.DOFade(1f, PanelDuration));
        seq.Join(rect.DOAnchorPos(target, PanelDuration).SetEase(Ease.OutCubic));
        seq.OnComplete(() => group.interactable = true);
        return seq;
    }

    public static Tween HidePanel(CanvasGroup group)
    {
        if (group == null) return null;

        group.DOKill();
        group.interactable = false;
        group.blocksRaycasts = false;

        return group.DOFade(0f, PanelDuration * 0.8f)
            .SetUpdate(true)
            .OnComplete(() => group.gameObject.SetActive(false));
    }

    public static void HideImmediate(CanvasGroup group)
    {
        if (group == null) return;

        group.DOKill();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.gameObject.SetActive(false);
    }

    public static Tween Pop(Transform target, float strength = 0.15f)
    {
        if (target == null) return null;

        target.DOKill(true);
        return target.DOPunchScale(Vector3.one * strength, 0.25f, 6, 0.6f).SetUpdate(true);
    }
}
