using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Caraher.FPController
{
	public class PlayerInputState : MonoBehaviour, SimpleInputActions.IPlayerActions
	{
		[SerializeField] private float gamepadMoveDeadzone = 0.01f;

		[Header("Character Input Values")]
		public Vector2 move;
		public Vector2 look;
		public bool jump;
		public bool sprint;
		public bool interact;
		public bool interactHeld;
		public bool crouch;

		[Header("Movement Settings")]
		public bool analogMovement;

		[Header("Mouse Cursor Settings")]
		public bool cursorLocked = true;
		public bool cursorInputForLook = true;

		private bool keyboardSprintHeld;
		private bool gamepadSprintLatched;

        SimpleInputActions controls;

        public void OnEnable()
        {
            if (controls == null)
            {
                controls = new SimpleInputActions();
                controls.Player.SetCallbacks(this);
            }
            controls.Player.Enable();
        }

        public void OnDisable()
        {
            controls.Player.Disable();
        }

#if ENABLE_INPUT_SYSTEM
        public void OnMove(InputAction.CallbackContext context)
		{
			MoveInput(context.ReadValue<Vector2>());
		}

		public void OnLook(InputAction.CallbackContext context)
		{
			if(cursorInputForLook)
			{
				LookInput(context.ReadValue<Vector2>());
			}
		}

		public void OnJump(InputAction.CallbackContext context)
		{
			JumpInput(context.performed);
		}

		public void OnSprint(InputAction.CallbackContext context)
		{
			SprintInput(context);
		}

		public void OnInteract(InputAction.CallbackContext context)
		{
			InteractInput(context.performed);

			InteractHoldInput(context.started || context.performed, context.canceled);
		}

		public void OnCrouch(InputAction.CallbackContext context)
		{
			CrouchInput(context.performed);
		}
#endif

        public void MoveInput(Vector2 newMoveDirection)
		{
			move = newMoveDirection;
			if (!HasMoveInput(move))
			{
				gamepadSprintLatched = false;
			}
			UpdateSprintState();
		} 

		public void LookInput(Vector2 newLookDirection)
		{
			look = newLookDirection;
		}

		public void JumpInput(bool newJumpState)
		{
			jump = newJumpState;
		}

		public void SprintInput(InputAction.CallbackContext context)
		{
			if (context.control?.device is Gamepad)
			{
				if (context.performed)
				{
					gamepadSprintLatched = HasMoveInput(move) && !gamepadSprintLatched;
					UpdateSprintState();
				}
				return;
			}

			keyboardSprintHeld = context.ReadValueAsButton();
			UpdateSprintState();
		}

		public void InteractInput(bool newInteractState)
		{
			interact = newInteractState;
		}

		public void InteractHoldInput(bool started, bool canceled)
		{
			interactHeld = started && !canceled;
			DebugHelper.Log("InteractHeld: " + interactHeld.ToString());
		}

		public void CrouchInput(bool newCrouchState)
		{
			crouch = newCrouchState;
		}

		public void ClearGameplayInput()
		{
			move = Vector2.zero;
			look = Vector2.zero;
			jump = false;
			interact = false;
			crouch = false;
			keyboardSprintHeld = false;
			gamepadSprintLatched = false;
			UpdateSprintState();
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			SetCursorState(cursorLocked);
		}

		private void SetCursorState(bool newState)
		{
			Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
		}

		private bool HasMoveInput(Vector2 moveInput)
		{
			return moveInput.sqrMagnitude > (gamepadMoveDeadzone * gamepadMoveDeadzone);
		}

		private void UpdateSprintState()
		{
			sprint = keyboardSprintHeld || (gamepadSprintLatched && HasMoveInput(move));
		}
    }
	
}
