using UnityEngine;

public class Interactable : MonoBehaviour
{
    public virtual void OnHoverEnter()
    {
        DebugHelper.Log($"Hovered: {gameObject.name}");
    }

    public virtual void OnHoverExit()
    {
        DebugHelper.Log($"Hovered Exit: {gameObject.name}");
    }

    public virtual void Interact()
    {

    }

    public virtual void InteractHeld(bool held)
    {

    }
}
