using System.Collections.Generic;
using UnityEngine;

namespace Caraher.FPController
{
    [DisallowMultipleComponent]
    public class PhysicsDragController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Camera used to define the drag ray. If blank, Camera.main is used.")]
        [SerializeField] private Transform cameraTransform;

        [Header("Tuning")]
        [Tooltip("Maximum spring force applied while dragging.")]
        [SerializeField] private float maxForce = 2000f;
        [Tooltip("Maximum torque applied by upright rotation assist.")]
        [SerializeField] private float maxTorque = 150f;

        private readonly List<CollisionIgnorePair> ignoredCollisionPairs = new();

        private DraggablePickup activePickup;
        private Rigidbody activeRigidbody;
        private Collider[] playerColliders;
        private Vector3 grabLocalPoint;
        private float currentHoldDistance;

        public bool IsDragging => activePickup != null;

        private struct CollisionIgnorePair
        {
            public Collider PlayerCollider;
            public Collider PickupCollider;
        }

        private void Awake()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            playerColliders = GetComponentsInChildren<Collider>(true);
        }

        private void OnDisable()
        {
            ReleaseDrag();
        }

        private void FixedUpdate()
        {
            if (!IsDragging || activePickup == null || activeRigidbody == null) return;

            if (!ValidateActiveDrag())
            {
                ReleaseDrag();
                return;
            }

            if (activePickup.UseRigidFollowMode)
            {
                ApplyRigidFollow();
            }
            else
            {
                ApplySpringForces();
            }
        }

        public bool TryBeginDrag(DraggablePickup pickup, RaycastHit hit)
        {
            if (IsDragging) return true;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (cameraTransform == null || pickup == null || !pickup.CanBeginDrag(this)) return false;

            Vector3 dragWorldPoint = pickup.GetDragWorldPoint(hit);
            float hitDistance = Vector3.Distance(cameraTransform.position, dragWorldPoint);
            if (hitDistance > pickup.MaxGrabDistance) return false;

            activePickup = pickup;
            activeRigidbody = pickup.CachedRigidbody;
            grabLocalPoint = activeRigidbody.transform.InverseTransformPoint(dragWorldPoint);
            currentHoldDistance = Mathf.Clamp(hitDistance, pickup.MinHoldDistance, pickup.MaxHoldDistance);

            activePickup.OnDragStarted(this);

            if (activePickup.IgnorePlayerCollisionWhileDragging) IgnorePlayerCollisions(true);

            return true;
        }

        public void ReleaseDrag()
        {
            if (activePickup == null) return;

            if (activePickup.IgnorePlayerCollisionWhileDragging) IgnorePlayerCollisions(false);

            activePickup.OnDragEnded();
            activePickup = null;
            activeRigidbody = null;
            grabLocalPoint = Vector3.zero;
        }

        private bool ValidateActiveDrag()
        {
            if (activePickup == null || activeRigidbody == null || cameraTransform == null) return false;
            if (!activePickup.isActiveAndEnabled || !activePickup.gameObject.activeInHierarchy) return false;

            Vector3 grabPoint = activeRigidbody.transform.TransformPoint(grabLocalPoint);
            return Vector3.Distance(grabPoint, GetTargetPoint()) <= activePickup.BreakDistance;
        }

        private void ApplySpringForces()
        {
            Vector3 targetPoint = GetTargetPoint();
            Vector3 grabPoint = activeRigidbody.transform.TransformPoint(grabLocalPoint);
            Vector3 grabVelocity = activeRigidbody.GetPointVelocity(grabPoint);
            Vector3 force = (targetPoint - grabPoint) * activePickup.SpringStrength - grabVelocity * activePickup.Damping;

            force = Vector3.ClampMagnitude(force, maxForce);

            if (activePickup.ApplyForceAtDragPoint)
            {
                activeRigidbody.AddForceAtPosition(force, grabPoint, ForceMode.Force);
            }
            else
            {
                activeRigidbody.AddForce(force, ForceMode.Force);
            }

            if (activePickup.AllowRotationAssist) ApplyRotationAssist();
        }

        private void ApplyRigidFollow()
        {
            Vector3 targetPoint = GetTargetPoint();
            Vector3 desiredPosition = targetPoint - activeRigidbody.transform.TransformVector(grabLocalPoint);
            float t = 1f - Mathf.Exp(-Mathf.Max(0.01f, activePickup.RigidFollowSharpness) * Time.fixedDeltaTime);

            activeRigidbody.MovePosition(Vector3.Lerp(activeRigidbody.position, desiredPosition, t));
        }

        private void ApplyRotationAssist()
        {
            Vector3 uprightError = Vector3.Cross(activeRigidbody.transform.up, Vector3.up);
            Vector3 uprightTorque = uprightError * activePickup.UprightRotationStrength - activeRigidbody.angularVelocity * (activePickup.Damping * 0.1f);

            activeRigidbody.AddTorque(Vector3.ClampMagnitude(uprightTorque, maxTorque), ForceMode.Acceleration);
        }

        private Vector3 GetTargetPoint()
        {
            return cameraTransform.position + cameraTransform.forward * currentHoldDistance;
        }

        private void IgnorePlayerCollisions(bool ignore)
        {
            if (!ignore)
            {
                for (int i = 0; i < ignoredCollisionPairs.Count; i++)
                {
                    CollisionIgnorePair pair = ignoredCollisionPairs[i];
                    if (pair.PlayerCollider != null && pair.PickupCollider != null)
                    {
                        Physics.IgnoreCollision(pair.PlayerCollider, pair.PickupCollider, false);
                    }
                }

                ignoredCollisionPairs.Clear();
                return;
            }

            ignoredCollisionPairs.Clear();

            Collider[] pickupColliders = activePickup.CachedColliders;
            if (playerColliders == null || pickupColliders == null) return;

            for (int i = 0; i < playerColliders.Length; i++)
            {
                Collider playerCollider = playerColliders[i];
                if (playerCollider == null || !playerCollider.enabled) continue;

                for (int j = 0; j < pickupColliders.Length; j++)
                {
                    Collider pickupCollider = pickupColliders[j];
                    if (pickupCollider == null || !pickupCollider.enabled || pickupCollider.isTrigger) continue;

                    Physics.IgnoreCollision(playerCollider, pickupCollider, true);
                    ignoredCollisionPairs.Add(new CollisionIgnorePair
                    {
                        PlayerCollider = playerCollider,
                        PickupCollider = pickupCollider
                    });
                }
            }
        }
    }
}
