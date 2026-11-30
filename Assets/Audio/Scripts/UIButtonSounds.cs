using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Put on a Canvas (or any UI root). Every Selectable under it (buttons,
// sliders, toggles, dropdowns) plays UIHover on hover/select and UIClick on
// click/submit. No changes to the menu scripts are needed.
public class UIButtonSounds : MonoBehaviour
{
    private void Start()
    {
        foreach (var s in GetComponentsInChildren<Selectable>(true))
            if (s.GetComponent<UISoundRelay>() == null)
                s.gameObject.AddComponent<UISoundRelay>();
    }
}
