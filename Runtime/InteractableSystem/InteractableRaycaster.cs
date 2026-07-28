using UnityEngine;

namespace Caraher.FPController
{
    [RequireComponent(typeof(PhysicsDragController))]
    public class InteractableRaycaster : MonoBehaviour
    {

        public LayerMask interactableLayermask;
        public float interactableRadius;
        public float interactableDistance;
        private GameObject hoveredInteractable;

        private Camera _mainCamera => Camera.main;
        private PlayerInputState _input;
        private PhysicsDragController _dragController;
        private Ray centerRay;
        private RaycastHit hit;

        private void Awake()
        {
            _input = GetComponent<PlayerInputState>();
            _dragController = GetComponent<PhysicsDragController>();
        }

        void LateUpdate()
        {
            HandleInteractableRaycasts();
        }

        private void HandleInteractableRaycasts()
        {
            if (_mainCamera == null) return;

            centerRay = new Ray(_mainCamera.transform.position, _mainCamera.transform.forward);

            if (Physics.Raycast(centerRay, out hit, interactableDistance, interactableLayermask))
            {
                if (hoveredInteractable != null && !hoveredInteractable.Equals(hit.collider.gameObject))
                {
                    hoveredInteractable.GetComponent<Interactable>().OnHoverExit();
                    hoveredInteractable = hit.collider.gameObject;
                    hit.collider.GetComponent<Interactable>().OnHoverEnter();
                }
                else if (hoveredInteractable == null)
                {
                    hoveredInteractable = hit.collider.gameObject;
                    hit.collider.GetComponent<Interactable>().OnHoverEnter();
                }

                if (_input.interact && hoveredInteractable != null)
                {
                    hit.collider.GetComponent<Interactable>().Interact();
                }

                if (hoveredInteractable != null)
                {
                    hoveredInteractable.GetComponent<Interactable>().InteractHeld(_input.interactHeld);
                }

                if (_input.interactHeld && _dragController != null)
                {
                    DraggablePickup pickup = hit.collider.GetComponentInParent<DraggablePickup>();
                    if (pickup != null) _dragController.TryBeginDrag(pickup, hit);
                }
            }
            else
            {
                if (hoveredInteractable != null)
                {
                    hoveredInteractable.GetComponent<Interactable>().OnHoverExit();
                }
                hoveredInteractable = null;
            }

            if (!_input.interactHeld && _dragController != null)
            {
                _dragController.ReleaseDrag();
            }

            _input.interact = false;
        }
    }
}
