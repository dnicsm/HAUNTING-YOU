
using UnityEngine;

public class KeyInventory : MonoBehaviour
{
    public static KeyInventory Instance { get; private set; }

    public int KeyCount { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        UpdateHUD(false);
    }

    public void AddKey()
    {
        KeyCount++;
        UpdateHUD(true);
    }

    public bool TryUseKey()
    {
        if (KeyCount <= 0)
            return false;

        KeyCount--;
        UpdateHUD(true);

        return true;
    }

    private void UpdateHUD(bool animate)
    {
        if (GameHUD.Instance != null)
            GameHUD.Instance.SetKeyCount(KeyCount, animate);
    }

    public void SetKeyCount(int amount)
    {
        KeyCount = Mathf.Max(0, amount);
        UpdateHUD(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
