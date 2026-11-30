using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonSounds : MonoBehaviour
{
    private void Start()
    {
        foreach (var s in GetComponentsInChildren<Selectable>(true))
            if (s.GetComponent<UISoundRelay>() == null)
                s.gameObject.AddComponent<UISoundRelay>();
    }
}
