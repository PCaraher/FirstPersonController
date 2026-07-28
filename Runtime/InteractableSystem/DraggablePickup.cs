using Caraher.FPController;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class DraggablePickup : MonoBehaviour
{
    [Tooltip("Optional world-space point to drag from. If blank, this uses the first child InteractableTrigger UITarget, then the raycast hit point.")]
    public Transform dragPointOverride;
    [Tooltip("If true, spring drag applies force at the drag point, which can rotate the object. If false, force is applied at center mass to reduce spin.")]
    public bool applyForceAtDragPoint;

    [Header("Drag Mode")]
    [Tooltip("If true, the object follows the target point directly with MovePosition. If false, spring forces pull it toward the target.")]
    [SerializeField] private bool useRigidFollowMode;
    [Tooltip("How quickly rigid follow mode moves the object toward the target point. Higher values feel snappier.")]
    [SerializeField] private float rigidFollowSharpness = 20f;

    [Header("Mass Balancing")]
    [Tooltip("If true, spring strength scales with Rigidbody mass so heavier objects need proportionally stronger forces.")]
    [SerializeField] private bool useMassBalancedForces = true;
    [Tooltip("Spring force multiplier per unit of Rigidbody mass when mass balancing is enabled.")]
    [SerializeField] private float springStrengthPerMass = 60f;

    [Header("Spring Drag")]
    [Tooltip("Closest distance from the camera that the object can be held.")]
    [SerializeField] private float minHoldDistance = 1.25f;
    [Tooltip("Farthest distance from the camera that the object can be held.")]
    [SerializeField] private float maxHoldDistance = 4f;
    [Tooltip("Spring force used when mass balancing is disabled.")]
    [SerializeField] private float springStrength = 180f;
    [Tooltip("How strongly the drag force resists the object's current velocity. Higher values reduce wobble.")]
    [SerializeField] private float damping = 30f;
    [Tooltip("Maximum distance from the camera where dragging can begin.")]
    [SerializeField] private float maxGrabDistance = 3.5f;
    [Tooltip("If the grabbed point gets this far from the target point, the drag automatically releases.")]
    [SerializeField] private float breakDistance = 2.5f;
    [Tooltip("Maximum Rigidbody mass this component is allowed to drag.")]
    [SerializeField] private float massLimit = 25f;
    [Tooltip("If true, the pickup ignores collisions with player colliders while being dragged.")]
    [SerializeField] private bool ignorePlayerCollisionWhileDragging = true;
    [Tooltip("If true, spring drag applies torque to help rotate the object upright.")]
    [SerializeField] private bool allowRotationAssist;
    [Tooltip("Strength of the upright rotation assist when enabled.")]
    [SerializeField] private float uprightRotationStrength = 100f;

    private Rigidbody cachedRigidbody;
    private Collider[] cachedColliders;
    private bool isBeingDragged;
    private bool cachedIsKinematic;
    private bool cachedUseGravity;
    private bool cachedDetectCollisions;
    private RigidbodyInterpolation cachedInterpolation;
    private CollisionDetectionMode cachedCollisionDetectionMode;
    private RigidbodyConstraints cachedConstraints;

    public Rigidbody CachedRigidbody => cachedRigidbody;
    public Collider[] CachedColliders => cachedColliders;
    public bool UseRigidFollowMode => useRigidFollowMode;
    public float RigidFollowSharpness => rigidFollowSharpness;
    public float MinHoldDistance => minHoldDistance;
    public float MaxHoldDistance => maxHoldDistance;
    public float SpringStrength => useMassBalancedForces ? Mathf.Max(0f, cachedRigidbody.mass * springStrengthPerMass) : springStrength;
    public float Damping => damping;
    public float MaxGrabDistance => maxGrabDistance;
    public float BreakDistance => breakDistance;
    public float MassLimit => massLimit;
    public bool IgnorePlayerCollisionWhileDragging => ignorePlayerCollisionWhileDragging;
    public bool AllowRotationAssist => allowRotationAssist;
    public float UprightRotationStrength => uprightRotationStrength;
    public bool ApplyForceAtDragPoint => applyForceAtDragPoint;

    private void Awake()
    {
        cachedRigidbody = GetComponent<Rigidbody>();
        cachedColliders = GetComponentsInChildren<Collider>(true);
        cachedIsKinematic = cachedRigidbody.isKinematic;
        cachedUseGravity = cachedRigidbody.useGravity;
        cachedDetectCollisions = cachedRigidbody.detectCollisions;
        cachedInterpolation = cachedRigidbody.interpolation;
        cachedCollisionDetectionMode = cachedRigidbody.collisionDetectionMode;
        cachedConstraints = cachedRigidbody.constraints;
    }

    public bool CanBeginDrag(PhysicsDragController controller)
    {
        return controller != null
            && isActiveAndEnabled
            && !isBeingDragged
            && cachedRigidbody != null
            && cachedRigidbody.mass <= massLimit;
    }

    public Vector3 GetDragWorldPoint(RaycastHit hit)
    {
        if (dragPointOverride != null) return dragPointOverride.position;

        InteractableTrigger trigger = GetComponentInChildren<InteractableTrigger>(true);
        if (trigger != null && trigger.UITarget != null) return trigger.UITarget.position;

        return hit.point;
    }

    public void OnDragStarted(PhysicsDragController controller)
    {
        if (!CanBeginDrag(controller)) return;

        DebugHelper.Log("Begin drag");

        isBeingDragged = true;
        cachedRigidbody.isKinematic = useRigidFollowMode;
        cachedRigidbody.useGravity = !useRigidFollowMode;
        cachedRigidbody.detectCollisions = true;
        cachedRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        cachedRigidbody.collisionDetectionMode = useRigidFollowMode
            ? CollisionDetectionMode.ContinuousSpeculative
            : CollisionDetectionMode.ContinuousDynamic;
        cachedRigidbody.constraints = cachedConstraints;
        cachedRigidbody.linearVelocity = Vector3.zero;
        cachedRigidbody.angularVelocity = Vector3.zero;
        cachedRigidbody.WakeUp();
    }

    public void OnDragEnded()
    {
        isBeingDragged = false;

        if (cachedRigidbody == null) return;

        DebugHelper.Log("Drag ended");
        if (InteractableUIFeedback.Instance != null)
        {
            InteractableUIFeedback.Instance.ClearFeedback();
        }

        cachedRigidbody.isKinematic = cachedIsKinematic;
        cachedRigidbody.useGravity = cachedUseGravity;
        cachedRigidbody.detectCollisions = cachedDetectCollisions;
        cachedRigidbody.interpolation = cachedInterpolation;
        cachedRigidbody.collisionDetectionMode = cachedCollisionDetectionMode;
        cachedRigidbody.constraints = cachedConstraints;
        cachedRigidbody.WakeUp();
    }
}
