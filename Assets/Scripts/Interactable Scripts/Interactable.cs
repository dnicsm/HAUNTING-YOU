using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public string promptMessage = "Press E to Interact";
    public bool isInteractable = true;

    public void Interact(IPlayerTarget player)
    {
        if (!isInteractable) return;
        OnInteract(player);
    }

    protected abstract void OnInteract(IPlayerTarget player);
}
