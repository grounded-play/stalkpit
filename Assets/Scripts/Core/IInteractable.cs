using UnityEngine;

public interface IInteractable
{
    string InteractHint { get; }
    void Interact(GameObject instigator);
}
