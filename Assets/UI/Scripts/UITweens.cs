using System.Collections.Generic;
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

    private static readonly Dictionary<RectTransform, Vector2> restPositions = new Dictionary<RectTransform, Vector2>();

    private static Vector2 RestPosition(RectTransform box)
    {
        if (!restPositions.TryGetValue(box, out Vector2 rest))
        {
            rest = box.anchoredPosition;
            restPositions[box] = rest;
        }
        return rest;
    }

    private static float OffscreenDistance(CanvasGroup group, RectTransform box)
    {
        RectTransform area = (RectTransform)group.transform;
        return area.rect.height * 0.5f + box.rect.height * 0.5f + 40f;
    }

    public static Sequence SlideOpen(CanvasGroup group, RectTransform box, float duration = 0.5f)
    {
        if (group == null) return null;
        if (box == null) return ShowPanel(group);

        Vector2 rest = RestPosition(box);
        group.DOKill();
        box.DOKill();

        group.gameObject.SetActive(true);
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = true;
        box.anchoredPosition = rest - new Vector2(0f, OffscreenDistance(group, box));

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetTarget(group);
        seq.Join(group.DOFade(1f, duration * 0.6f));
        seq.Join(box.DOAnchorPos(rest, duration).SetEase(Ease.OutBack, 0.8f));
        seq.OnComplete(() => group.interactable = true);
        return seq;
    }

    public static Sequence SlideClose(CanvasGroup group, RectTransform box, float duration = 0.35f)
    {
        if (group == null) return null;
        if (box == null)
        {
            HidePanel(group);
            return null;
        }

        Vector2 rest = RestPosition(box);
        group.DOKill();
        box.DOKill();
        group.interactable = false;
        group.blocksRaycasts = false;

        Vector2 below = rest - new Vector2(0f, OffscreenDistance(group, box));

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetTarget(group);
        seq.Join(box.DOAnchorPos(below, duration).SetEase(Ease.InCubic));
        seq.Join(group.DOFade(0f, duration).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            group.gameObject.SetActive(false);
            box.anchoredPosition = rest;
        });
        return seq;
    }

    public static Tween FadeOpen(CanvasGroup group, float duration = 0.4f)
    {
        if (group == null) return null;

        group.DOKill();
        group.gameObject.SetActive(true);
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = true;

        return group.DOFade(1f, duration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .OnComplete(() => group.interactable = true);
    }

    public static Tween FadeClose(CanvasGroup group, float duration = 0.3f)
    {
        if (group == null) return null;

        group.DOKill();
        group.interactable = false;
        group.blocksRaycasts = false;

        return group.DOFade(0f, duration)
            .SetEase(Ease.InQuad)
            .SetUpdate(true)
            .OnComplete(() => group.gameObject.SetActive(false));
    }

    public static Tween Pop(Transform target, float strength = 0.15f)
    {
        if (target == null) return null;

        target.DOKill(true);
        return target.DOPunchScale(Vector3.one * strength, 0.25f, 6, 0.6f).SetUpdate(true);
    }
}
