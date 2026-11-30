
using UnityEngine;

public class KeyHUDReferences : MonoBehaviour
{
    public static KeyHUDReferences Instance { get; private set; }

    [SerializeField] private RectTransform keyTarget;

    public RectTransform KeyTarget => keyTarget;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
