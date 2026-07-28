using UnityEngine;
using UnityEngine.Events;

public class AnimatedInteractable : Interactable
{
    public enum AnimationType
    {
        Trigger, Toggle
    }

    [Tooltip("Animation Type.\nTrigger: Play the animation.\nToggle: Track bool state internally.")]
    public AnimationType animationType;
    [Tooltip("The Animator you want to play on Interact")]
    public Animator animator;
    [Header("Impact Response")]
    [SerializeField] private bool scaleByImpactSpeed = true;
    [SerializeField] private float minImpactSpeed = 2f;
    [SerializeField] private float maxImpactSpeed = 20f;
    [SerializeField] private AnimationCurve impactStrengthCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    private bool toggleValue;
    private float pendingImpactSpeed = -1f;

    [Header("Events")]
    public UnityEvent<bool> OnAnimationPlay;

    public override void Interact()
    {
        float animationStrength = ConsumeAnimationStrength();

        switch (animationType)
        {
            case AnimationType.Trigger:
                break;
            case AnimationType.Toggle:
                toggleValue = !toggleValue;
                break;
            default:
                break;
        }

        if (animator)
        {
            switch (animationType)
            {
                case AnimationType.Trigger:
                    animator.SetTrigger("Play");
                    break;
                case AnimationType.Toggle:
                    animator.SetBool("Toggle", toggleValue);
                    break;
                default:
                    break;
            }
        }

        OnAnimationPlay?.Invoke(toggleValue);
    }

    public void SetPendingImpactSpeed(float impactSpeed)
    {
        pendingImpactSpeed = impactSpeed;
    }

    private float ConsumeAnimationStrength()
    {
        if (pendingImpactSpeed < 0f || !scaleByImpactSpeed)
        {
            pendingImpactSpeed = -1f;
            return 1f;
        }

        float normalizedSpeed = Mathf.InverseLerp(minImpactSpeed, Mathf.Max(minImpactSpeed, maxImpactSpeed), pendingImpactSpeed);
        pendingImpactSpeed = -1f;

        if (impactStrengthCurve == null || impactStrengthCurve.length == 0)
        {
            return normalizedSpeed;
        }

        return Mathf.Clamp01(impactStrengthCurve.Evaluate(normalizedSpeed));
    }
}
