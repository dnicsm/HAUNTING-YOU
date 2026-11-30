
using UnityEngine;
using TMPro;

public class InteractionPrompt : MonoBehaviour
{
    [SerializeField] private GameObject promptObject;
    [SerializeField] private TMP_Text promptText;

    private void Awake()
    {
        if (promptObject == null)
            promptObject = gameObject;

        promptObject.SetActive(false);
    }

    public void Show(string message = "[E] Open")
    {
        if (promptObject == null)
            return;

        if (promptText != null)
            promptText.text = message;

        promptObject.SetActive(true);
    }

    public void Hide()
    {
        if (promptObject != null)
            promptObject.SetActive(false);
    }
}
