using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UISoundRelay : MonoBehaviour,
    IPointerEnterHandler, ISelectHandler, IPointerClickHandler, ISubmitHandler
{
    private Selectable selectable;

    private void Awake() => selectable = GetComponent<Selectable>();

    private bool Usable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e) { if (Usable) AudioManager.Play(Sfx.UIHover); }
    public void OnSelect(BaseEventData e) { if (Usable && !(e is PointerEventData)) AudioManager.Play(Sfx.UIHover); }
    public void OnPointerClick(PointerEventData e) { if (Usable) AudioManager.Play(Sfx.UIClick); }
    public void OnSubmit(BaseEventData e) { if (Usable) AudioManager.Play(Sfx.UIClick); }
}
