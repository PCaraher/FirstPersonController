using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;


#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Caraher.FPController
{
	[RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class FirstPersonController : MonoBehaviour
	{
		[Header("Movement")]
		[Tooltip("Move speed of the character in m/s")]
		public float MoveSpeed = 4.0f;
		[Tooltip("Sprint speed of the character in m/s")]
		public float SprintSpeed;
		[Tooltip("Rotation speed of the character")]
		public float RotationSpeed = 1.0f;
		[Tooltip("Acceleration and deceleration")]
		public float SpeedChangeRate = 10.0f;

		[Header("Jump and Gravity")]
		[Tooltip("The height the player can jump")]
		public float JumpHeight = 1.2f;
		[Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
		public float Gravity = -15.0f;
		[Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
		public float JumpTimeout = 0.1f;
		[Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
		public float FallTimeout = 0.15f;

		[Header("Ground Check")]
		[Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
		public bool Grounded = true;
		[Tooltip("Useful for rough ground")]
		public float GroundedOffset = -0.14f;
		[Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
		public float GroundedRadius = 0.5f;
		[Tooltip("What layers the character uses as ground")]
		public LayerMask GroundLayers;

		[Header("Cinemachine")]
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
		public GameObject CinemachineCameraTarget;
		[Tooltip("Noise component used for head bob animation")]
		public CinemachineBasicMultiChannelPerlin cinemachineHeadBob;
		[Tooltip("How far in degrees can you move the camera up")]
		public float TopClamp = 90.0f;
		[Tooltip("How far in degrees can you move the camera down")]
		public float BottomClamp = -90.0f;

		[Header("Head Bob")]
		[Tooltip("How much vertical camera offset is added while airborne")]
		[SerializeField] private float airHeightMultiplier = 0.05f;
		[Tooltip("How quickly the airborne camera offset eases")]
		[SerializeField] private float airSmoothTime = 0.1f;
		[Tooltip("How quickly head bob amplitude and frequency ease toward their targets")]
		public float headBobDeceleration = 0;

		[Header("Footsteps")]
		[Tooltip("Raised when a footstep should play")]
		public UnityEvent<SurfaceType, Transform, bool> OnFootStep;
		[Tooltip("Raised when a jump starts")]
		public UnityEvent<SurfaceType, Transform> OnJumpStarted;
		[Tooltip("Raised when the player lands after being airborne")]
		public UnityEvent<SurfaceType, Transform> OnJumpLanded;
		[Tooltip("Transform used as the source for footstep and jump audio")]
		public Transform foostepAudioSource;
		[Tooltip("Base time between footstep events")]
		[SerializeField] private float stepInterval = 0.5f;

		[Header("Slide")]
		[Tooltip("How long the slide lasts before it can end")]
		[SerializeField] float SlideDuration = 1.0f;
		[Tooltip("How quickly slide speed decays")]
		[SerializeField] float SlideDecayRate = 8f;
		[Tooltip("Multiplier applied to the current speed when a slide starts")]
		[SerializeField] float SlideSpeedBoost = 1.2f;
		[Tooltip("Camera height offset while sliding")]
		[SerializeField] float SlideHeadOffset = -1f;
		[Tooltip("Radius of the trigger collider enabled while sliding")]
		[SerializeField] float SlideTriggerRadius = 2f;
		[Tooltip("Local center offset of the slide trigger collider")]
		[SerializeField] Vector3 SlideTriggerOffset = new Vector3(0f, 0.9f, 0f);

		// cinemachine
		private float _cinemachineTargetPitch;

		// player
		[SerializeField] private float _speed;
        private float _targetSpeed;
        private float _rotationVelocity;
		private float _verticalVelocity;
		private float _terminalVelocity = 53.0f;
        Vector3 inputDirection;

        // timeout deltatime
        private float _jumpTimeoutDelta;
		private float _fallTimeoutDelta;

	
#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private CharacterController _controller;
		private PlayerInputState _input;

		private const float _threshold = 0.001f;

		private bool IsCurrentDeviceMouse
		{
			get
			{
				#if ENABLE_INPUT_SYSTEM
				return _playerInput.currentControlScheme == "KeyboardMouse";
				#else
				return false;
				#endif
			}
		}

        private float baseCameraY;
        private float airOffset;
        private float airOffsetVelocity; // for SmoothDamp

        private float stepCycle;
        private float nextStep;
		private SurfaceType currentSurface;

        bool _isSliding;
		public bool IsSliding { get => _isSliding; }
        public Vector3 SlideDirection => _slideDirection.sqrMagnitude > _threshold ? _slideDirection.normalized : transform.forward;
        float _slideSpeed;
        float _slideTimer;
        Vector3 _slideDirection;
		private SphereCollider _slideTriggerCollider;

		private void Start()
		{
			_controller = GetComponent<CharacterController>();
			_input = GetComponent<PlayerInputState>();
#if ENABLE_INPUT_SYSTEM
			_playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

			// reset our timeouts on start
			_jumpTimeoutDelta = JumpTimeout;
			_fallTimeoutDelta = FallTimeout;

			baseCameraY = CinemachineCameraTarget.transform.localPosition.y;
			EnsureSlideTrigger();
		}

		private void Update()
		{
			JumpAndGravity();
			GroundedCheck();
			Move();
		}

		private void LateUpdate()
		{
			CameraRotation();
            HeadBob(_speed, _input.sprint, _verticalVelocity);
			HandleFootsteps(_speed, _input.sprint);
        }

		private void GroundedCheck()
		{
			bool airborne = !Grounded;

            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);

            Ray ray = new Ray(spherePosition, Vector3.down);

			if (Physics.Raycast(ray, out RaycastHit hitInfo, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore))
			{
                if (hitInfo.collider.TryGetComponent<PhysicsSurface>(out PhysicsSurface component))
				{
					currentSurface = component.surfaceType;
				}
            }

			if (Grounded && airborne)
			{
				// Just landed
				OnJumpLanded?.Invoke(currentSurface, foostepAudioSource);
			}
		}

        /// <summary>
        /// Calculate the camera vertical offset using using current speed
        /// </summary>
        private void HeadBob(float speed, bool sprint, float verticalVelocity)
		{
            if (Grounded)
            {
				float speedRatio = Mathf.Clamp01(speed / MoveSpeed);
                float targetFrequency = sprint ? 2 : 1;

                cinemachineHeadBob.AmplitudeGain =
                    Mathf.Lerp(cinemachineHeadBob.AmplitudeGain, _isSliding ? 0 : speedRatio, Time.deltaTime * headBobDeceleration);

                cinemachineHeadBob.FrequencyGain =
                    Mathf.Lerp(cinemachineHeadBob.FrequencyGain, targetFrequency, Time.deltaTime * headBobDeceleration);

                // Reset air offset
                airOffset = Mathf.SmoothDamp(airOffset, _isSliding ? SlideHeadOffset : 0f, ref airOffsetVelocity, airSmoothTime);
            }
            else
            {
                // Disable headbob in air
                cinemachineHeadBob.AmplitudeGain =
                    Mathf.Lerp(cinemachineHeadBob.AmplitudeGain, 0, Time.deltaTime * headBobDeceleration);

                // Create vertical offset from velocity
                float targetOffset = verticalVelocity * airHeightMultiplier;

                airOffset = Mathf.SmoothDamp(airOffset, targetOffset, ref airOffsetVelocity, airSmoothTime);
            }

            // Apply vertical offset
            CinemachineCameraTarget.transform.localPosition =
                new Vector3(CinemachineCameraTarget.transform.localPosition.x,
                            baseCameraY + airOffset,
                            CinemachineCameraTarget.transform.localPosition.z);
        }

        private void HandleFootsteps(float speed, bool sprint)
        {
            if (!Grounded || speed <= 0.1f || _controller.velocity.magnitude <= 0.2f)
                return;

            float frequency = cinemachineHeadBob.FrequencyGain;

            // Advance step cycle based on frequency
            stepCycle += Time.deltaTime * frequency;

            if (stepCycle > nextStep)
            {
                nextStep = stepCycle + stepInterval;
				OnFootStep?.Invoke(currentSurface, foostepAudioSource, sprint);
            }
        }

        private void CameraRotation()
		{
			// if there is an input
			if (_input.look.sqrMagnitude >= _threshold)
			{
				//Don't multiply mouse input by Time.deltaTime
				float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
				
				_cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
				_rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;

				// clamp our pitch rotation
				_cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

				// Update Cinemachine camera target pitch
				CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0.0f, 0.0f);

				// rotate the player left and right
				transform.Rotate(Vector3.up * _rotationVelocity);
			}
		}		

        private void Move()
		{
            if (!_isSliding && Grounded && _input.crouch && _input.sprint && _controller.velocity.magnitude > MoveSpeed)
            {
                StartSlide();
            }

			// set target speed based on move speed, sprint speed and if sprint is pressed
			if (_isSliding)
			{
				HandleSlide();
			}
			else
			{
				if (Grounded)
				{
					_targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;
				}
				else
				{
					// How to tell if move was initiated while in air?
					if (_targetSpeed <= 0.0f)
					{
						_targetSpeed = MoveSpeed;
					}
				}
			}

			// if there is no input, set the target speed to 0
			if (_input.move == Vector2.zero) _targetSpeed = 0.0f;

			// a reference to the players current horizontal velocity
			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;

			float speedOffset = 0.1f;
			float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

			// accelerate or decelerate to target speed
			if (currentHorizontalSpeed < _targetSpeed - speedOffset || currentHorizontalSpeed > _targetSpeed + speedOffset)
			{
				// creates curved result rather than a linear one giving a more organic speed change
				// note T in Lerp is clamped, so we don't need to clamp our speed
				_speed = Mathf.Lerp(currentHorizontalSpeed, _targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);

				// round speed to 3 decimal places
				_speed = Mathf.Round(_speed * 1000f) / 1000f;
			}
			else
			{
				_speed = _targetSpeed;
			}

			if (Grounded && _input.move != Vector2.zero)
			{
                // normalise input direction
                inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;
            }

            // if there is a move input rotate player when the player is moving
            if (_isSliding)
            {
                inputDirection = _slideDirection;
            }
            else if (_input.move != Vector2.zero)
            {
                // normalise input direction
                inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

                // move
                inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
			}

			// move the player
			_controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
		}		

        void StartSlide()
        {
            _isSliding = true;
            _slideTimer = SlideDuration;

            float currentSpeed = new Vector3(_controller.velocity.x, 0, _controller.velocity.z).magnitude;

            _slideSpeed = currentSpeed * SlideSpeedBoost;

            _slideDirection = new Vector3(_controller.velocity.x, 0, _controller.velocity.z).normalized;
			SetSlideTriggerActive(true);
        }

        void HandleSlide()
        {
            _slideTimer -= Time.deltaTime;

            _slideSpeed = Mathf.MoveTowards(_slideSpeed, 0f, SlideDecayRate * Time.deltaTime);

            _targetSpeed = _slideSpeed;

			if (!_input.crouch) // Can only end the slide when exiting crouch
			{
				if (_slideTimer <= 0f || _slideSpeed <= 0f)
				{
					_isSliding = false;
					_targetSpeed = 0f;
					SetSlideTriggerActive(false);
				} 
			}
        }

		private void EnsureSlideTrigger()
		{
			_slideTriggerCollider = GetComponent<SphereCollider>();
			if (_slideTriggerCollider == null)
			{
				_slideTriggerCollider = gameObject.AddComponent<SphereCollider>();
			}

			_slideTriggerCollider.isTrigger = true;
			_slideTriggerCollider.radius = SlideTriggerRadius;
			_slideTriggerCollider.center = SlideTriggerOffset;
			_slideTriggerCollider.enabled = false;
		}

		private void SetSlideTriggerActive(bool isActive)
		{
			if (_slideTriggerCollider == null)
			{
				EnsureSlideTrigger();
			}

			_slideTriggerCollider.enabled = isActive;
		}

        private void JumpAndGravity()
		{
			if (Grounded)
			{
				// reset the fall timeout timer
				_fallTimeoutDelta = FallTimeout;

				// stop our velocity dropping infinitely when grounded
				if (_verticalVelocity < 0.0f)
				{
					_verticalVelocity = -2f;
				}

				// Jump
				if (_input.jump && _jumpTimeoutDelta <= 0.0f)
				{
					// the square root of H * -2 * G = how much velocity needed to reach desired height
					_verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
					OnJumpStarted?.Invoke(currentSurface, foostepAudioSource);
				}

				// jump timeout
				if (_jumpTimeoutDelta >= 0.0f)
				{
					_jumpTimeoutDelta -= Time.deltaTime;
				}
			}
			else
			{
				// reset the jump timeout timer
				_jumpTimeoutDelta = JumpTimeout;

				// fall timeout
				if (_fallTimeoutDelta >= 0.0f)
				{
					_fallTimeoutDelta -= Time.deltaTime;
				}

				// if we are not grounded, do not jump
				_input.jump = false;
			}

			// apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
			if (_verticalVelocity < _terminalVelocity)
			{
				_verticalVelocity += Gravity * Time.deltaTime;
			}
		}

		private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
		{
			if (lfAngle < -360f) lfAngle += 360f;
			if (lfAngle > 360f) lfAngle -= 360f;
			return Mathf.Clamp(lfAngle, lfMin, lfMax);
		}

		private void OnDrawGizmosSelected()
		{
			Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
			Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

			if (Grounded) Gizmos.color = transparentGreen;
			else Gizmos.color = transparentRed;

			// when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
			Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
		}
    }
}
