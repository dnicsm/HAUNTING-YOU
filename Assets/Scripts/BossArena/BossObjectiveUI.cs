using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class BossObjectiveUI : MonoBehaviour
{
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private string counterFormat = "Lanterns {0}/{1}";

    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        Hide();
    }

    public void Show()
    {
        group.alpha = 1f;
    }

    public void Hide()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    public void SetCount(int lit, int total)
    {
        if (counterText != null)
            counterText.text = string.Format(counterFormat, lit, total);
    }
}
