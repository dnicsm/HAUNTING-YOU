
using UnityEngine;
using TMPro;

public class KeyInventory : MonoBehaviour
{
    public static KeyInventory Instance { get; private set; }

    [Header("Key HUD")]
    [SerializeField] private TMP_Text keyAmountText;

    public int KeyCount { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        UpdateHUD();
    }

    public void AddKey()
    {
        KeyCount++;
        UpdateHUD();
    }

    public bool TryUseKey()
    {
        if (KeyCount <= 0)
            return false;

        KeyCount--;
        UpdateHUD();

        return true;
    }

    private void UpdateHUD()
    {
        if (keyAmountText != null)
            keyAmountText.text = KeyCount.ToString();
    }
}
