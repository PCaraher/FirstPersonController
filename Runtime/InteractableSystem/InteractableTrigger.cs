using UnityEngine;
using UnityEngine.Events;

public class InteractableTrigger : Interactable
{
    public Interactable[] interactables;

    [Header("OnHovered settings")]
    public Transform UITarget;
    public string DisplayText;
    public Sprite OnHoveredSprite;
    public Sprite OnInteractSprite;

    public UnityEvent HoverEnter;
    public UnityEvent HoverExit;
    public UnityEvent<bool> OnInteractHeld;

    private bool held;

    public override void Interact()
    {
        if (interactables != null) 
        {
            for (int i = interactables.Length - (1); i >= 0; i--)
            {
                interactables[i].Interact();
            }
        }
    }

    public override void InteractHeld(bool _held)
    {
        held = _held;
        OnInteractHeld?.Invoke(held);

        if (held && InteractableUIFeedback.Instance != null && HasHeldFeedback())
        {
            InteractableUIFeedback.Instance.SetFeedback(UITarget != null ? UITarget : transform, "", OnInteractSprite);
        }
        else
        {
            if (InteractableUIFeedback.Instance != null && HasHoverFeedback())
            {
                InteractableUIFeedback.Instance.SetFeedback(UITarget != null ? UITarget : transform, DisplayText, OnHoveredSprite);
            }
        }
    }

    public override void OnHoverEnter()
    {
        HoverEnter?.Invoke();

        if (InteractableUIFeedback.Instance != null && HasHoverFeedback())
        {
            InteractableUIFeedback.Instance.SetFeedback(UITarget != null ? UITarget : transform, DisplayText, OnHoveredSprite);
        }
    }

    public override void OnHoverExit()
    {
        if (held) return;
        HoverExit?.Invoke();

        if (InteractableUIFeedback.Instance != null)
        {
            InteractableUIFeedback.Instance.ClearFeedback();
        }
    }

    private bool HasHoverFeedback()
    {
        return !string.IsNullOrEmpty(DisplayText) || OnHoveredSprite != null;
    }

    private bool HasHeldFeedback()
    {
        return OnInteractSprite != null;
    }
}
