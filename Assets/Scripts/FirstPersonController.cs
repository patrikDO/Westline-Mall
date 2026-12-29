using UnityEngine;

namespace Westline
{
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-20)]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private float walkSpeed = 4.4f;
        [SerializeField] private float runSpeed = 6.6f;
        [SerializeField] private float sensitivity = 2f;
        [SerializeField] private float jumpHeight = 0.95f;
        [SerializeField] private float gravity = 21f;
        [SerializeField] private float airControl = 9f;
        [SerializeField] private float jumpBuffer = 0.13f;
        [SerializeField] private float chainWindow = 0.24f;
        [SerializeField] private float speedPerJump = 0.9f;

        private CharacterController controller;
        private float pitch;
        private float fallSpeed;
        private float jumpBonus;
        private float drinkEndsAt;
        private bool throttleHeld, grappleKey;
        internal void AccelerateScooter() => throttleHeld = ScooterMounted && !suspended;
        internal void HoldGrappleWithKey(bool keyboard) => grappleKey = keyboard;

        internal void UpdateHolds(bool primary, bool key)
        {
            if (!primary) throttleHeld = false;
            if (Pulling && !(grappleKey ? key : primary)) ReleaseGrapple();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) UpdateHolds(false, false);
        }
        internal float DrinkRemaining => Mathf.Max(0, drinkEndsAt - Time.time);
        internal void SetDrinkBoost(float duration) => drinkEndsAt = Time.time + duration;
        private const float ScooterLaunch = 12f;
        private const float ScooterCruise = 34f;
        private const float ScooterAcceleration = 44f;
        private const float ScooterBraking = 210f;
        internal float StimUntil { get; set; }
        internal float CoffeeUntil { get; set; }
        internal float JumpHeight => Time.time < CoffeeUntil ? 2f * jumpHeight : jumpHeight;
        internal float TravelSpeed(bool running) => ScooterMounted ? ScooterCruise :
            (running ? runSpeed : walkSpeed) * (Time.time < StimUntil ? 1.5f : 1f) * (DrinkRemaining > 0 ? 1f + MallPrototype.DrinkSpeedPercent / 100f : 1f) + jumpBonus;
        private float jumpQueuedUntil = -1f;
        private float landedAt;
        private Vector3 horizontalVelocity;
        private bool wasGrounded;
        private bool hasJumped;
        internal bool PopBoots { get; set; }
        internal System.Action OnAirJump { get; set; }
        internal System.Action<Vector3, Vector3, float> OnScooterTravel { get; set; }
        private bool airJumpReady;
        private bool suspended;
        private Vector3 pullPoint;
        private Vector3 pullDirection;
        private Vector3 pullWaypoint, pullApproach;
        private const float PullSpeed = 80f;
        private const float MaxMoveStep = 0.85f;
        private AudioSource footstepSource;
        private AudioClip footstep;
        private float strideTravel;
        private int stepIndex;
        private bool sprintToggled;
        private bool gripSneakers;

        public Camera View => view;
        internal int CapturedFrame { get; private set; } = -1;
        public bool HasMouse => Cursor.lockState == CursorLockMode.Locked;
        internal bool Pulling { get; private set; }
        internal float LookSensitivity { get => sensitivity; set => sensitivity = value; }
        internal float LookPitch => pitch;
        internal bool ToggleSprint { get; private set; }
        internal bool RepeatJump { get; private set; } = true;
        internal bool ScooterMounted { get; private set; }
        internal float ScooterThrottle => Mathf.Clamp01(horizontalVelocity.magnitude / ScooterCruise);
        internal bool IsGrounded => controller.isGrounded;
        private System.Action jetLanding;
        private float diveExpires;
        internal bool JetDiving => jetLanding != null;
        internal bool CanJetDive => !suspended && !Pulling && !ScooterMounted && !JetDiving &&
            !controller.isGrounded && (hasJumped || fallSpeed < -4f);

        internal bool BeginJetDive(System.Action onImpact)
        {
            if(!CanJetDive || onImpact == null) return false;
            jetLanding = onImpact;
            diveExpires = Time.time + .95f;
            jumpQueuedUntil = -1;
            airJumpReady = false;
            return true;
        }

        internal void CancelJetDive() => jetLanding = null;
        internal bool CanMountScooter => controller.isGrounded && !Pulling && !suspended;
        internal float JumpChainWindow => chainWindow + (gripSneakers ? 0.07f : 0f);

        internal void Configure(Camera camera) => view = camera;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            pitch = Mathf.DeltaAngle(0f, view.transform.localEulerAngles.x);
        }

        private void Start()
        {
            footstep = Resources.Load<AudioClip>("Westline/Footstep");
            if (footstep != null)
            {
                footstepSource = gameObject.AddComponent<AudioSource>();
                footstepSource.playOnAwake = false;
            }
            SetMouseLock(!suspended);
        }

        private void OnDisable() => SetMouseLock(false);

        private void Update()
        {
            if (suspended)
                return;

            UpdateHolds(HasMouse && Input.GetMouseButton(0), HasMouse && Input.GetKey(KeyCode.G));
            if (!HasMouse)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    CapturedFrame = Time.frameCount;
                    SetMouseLock(true);
                }
                MovePlayer(Vector2.zero, false, false, Time.deltaTime, Time.time);
                return;
            }

            transform.Rotate(0f, Input.GetAxisRaw("Mouse X") * sensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -80f, 80f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            ApplyMovementInput(input, Input.GetKey(KeyCode.LeftShift), Input.GetKeyDown(KeyCode.LeftShift),
                Input.GetKey(KeyCode.Space), Input.GetKeyDown(KeyCode.Space), Time.deltaTime, Time.time);
        }

        internal void ConfigureMovementOptions(bool toggleSprint, bool repeatJump)
        {
            ToggleSprint = toggleSprint;
            RepeatJump = repeatJump;
            sprintToggled = false;
        }

        internal void ApplyMovementInput(Vector2 input, bool sprintHeld, bool sprintPressed,
            bool jumpHeld, bool jumpPressed, float deltaTime, float now)
        {
            if (!ScooterMounted && ToggleSprint && sprintPressed)
                sprintToggled = !sprintToggled;
            if (ScooterMounted && jumpPressed)
                SetScooterMounted(false);
            // Buffer the press edge only. Holding Space must never queue an extra
            // jump for a landing that happens after the key was released.
            MovePlayer(input, ToggleSprint ? sprintToggled : sprintHeld, !ScooterMounted && jumpPressed,
                deltaTime, now, !ScooterMounted && RepeatJump && jumpHeld);
        }

        internal void SetScooterMounted(bool mounted)
        {
            ScooterMounted = mounted;
            throttleHeld = false;
            sprintToggled = false;
            jumpQueuedUntil = -1f;
            jumpBonus = 0f;
            hasJumped = airJumpReady = false;
        }

        internal void SetGripSneakers(bool equipped) => gripSneakers = equipped;

        internal void SetSuspended(bool paused)
        {
            suspended = paused;
            if (paused)
            {
                sprintToggled = false;
                UpdateHolds(false, false);
            }
            SetMouseLock(!paused);
        }

        internal bool RestoreCheckpointPose(Vector3 floor, float yaw, float savedPitch)
        {
            var position = floor + Vector3.up * 0.08f;
            float axis = Mathf.Max(0f, controller.height * 0.5f - controller.radius);
            Vector3 center = position + controller.center;
            if (Physics.CheckCapsule(center - Vector3.up * axis, center + Vector3.up * axis,
                controller.radius, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore))
                return false;

            CancelJetDive();
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            pitch = Mathf.Clamp(savedPitch, -80f, 80f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            fallSpeed = 0f;
            jumpBonus = 0f;
            hasJumped = airJumpReady = false;
            wasGrounded = false;
            strideTravel = 0f;
            Pulling = false;
            sprintToggled = false;
            jumpQueuedUntil = -1f;
            return true;
        }

        internal void MovePlayer(Vector2 input, bool running, bool jumpPressed, float deltaTime, float now,
            bool repeatHeld = false)
        {
            if (Pulling)
            {
                MoveGrapple(deltaTime);
                return;
            }

            bool grounded = controller.isGrounded;
            if (grounded && !wasGrounded)
                landedAt = now;
            wasGrounded = grounded;

            if (JetDiving && now > diveExpires) CancelJetDive();
            if (jumpPressed && !JetDiving)
                jumpQueuedUntil = now + jumpBuffer + (gripSneakers ? 0.03f : 0f);

            float timeOnGround = now - landedAt;
            if (grounded && timeOnGround > JumpChainWindow)
            {
                jumpBonus = 0f;
                hasJumped = airJumpReady = false;
            }

            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            bool moving = input.sqrMagnitude > 0.01f;
            if (JetDiving)
                fallSpeed = -16.5f;
            else if (grounded && (repeatHeld || now <= jumpQueuedUntil))
            {
                // A buffered jump also counts if it launches on the first grounded frame.
                jumpBonus = hasJumped && moving ? jumpBonus + speedPerJump : 0f;
                hasJumped = true;
                airJumpReady = PopBoots;
                jumpQueuedUntil = -1f;
                fallSpeed = Mathf.Sqrt(2f * gravity * JumpHeight);
            }
            else if (!grounded && airJumpReady && jumpPressed)
            {
                // An intentional second tap only. Holding Space still chains floor jumps.
                airJumpReady = false;
                jumpQueuedUntil = -1f;
                fallSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                OnAirJump?.Invoke();
            }
            else
            {
                if (grounded) airJumpReady = false;
                fallSpeed = grounded ? -2f : fallSpeed - gravity * deltaTime;
            }

            float speed = TravelSpeed(running);
            if (ScooterMounted)
                horizontalVelocity = RideScooter(input, deltaTime);
            else if (grounded)
                horizontalVelocity = direction * speed;
            else if (moving)
            {
                var target = direction * Mathf.Max(speed, horizontalVelocity.magnitude);
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, target, airControl * deltaTime);
            }

            Vector3 before = transform.position;
            // Keep individual collision sweeps short without limiting chain speed.
            // Brake lateral drift only during a dive. Keep jump-chain momentum for the rebound.
            Vector3 displacement = ((JetDiving ? Vector3.zero : horizontalVelocity) + Vector3.up * fallSpeed) * deltaTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(displacement.magnitude / MaxMoveStep));
            Vector3 step = displacement / steps;
            var hit = CollisionFlags.None;
            for (int i = 0; i < steps; i++)
            {
                var last = transform.position;
                hit |= controller.Move(step);
                if ((transform.position - last).sqrMagnitude < 0.00000001f) break;
                // A later collision must not cancel an earlier full-speed impact in this frame.
                if (ScooterMounted && throttleHeld && input.y >= -.1f && grounded)
                    OnScooterTravel?.Invoke(last, transform.position, deltaTime / steps);
            }
            if (JetDiving && (hit & CollisionFlags.Below) != 0)
            {
                var impact = jetLanding;
                CancelJetDive();
                fallSpeed = -2f;
                landedAt = now;
                impact();
            }
            if ((hit & CollisionFlags.Sides) != 0)
            {
                if (ScooterMounted && deltaTime > 0f)
                    horizontalVelocity = Vector3.ProjectOnPlane(transform.position - before, Vector3.up) / deltaTime;
            }
            if (ScooterMounted)
                strideTravel = 0f;
            else
                AddFootstep(before, grounded, running);
            if ((hit & CollisionFlags.Above) != 0 && fallSpeed > 0f)
                fallSpeed = 0f;
        }

        private Vector3 RideScooter(Vector2 input, float deltaTime)
        {
            // The mouse steers. A/D lean into a turn, S brakes even under power.
            if (input.y < -0.1f)
                return Vector3.MoveTowards(horizontalVelocity, Vector3.zero, ScooterBraking * deltaTime);
            if (!throttleHeld)
                return Vector3.MoveTowards(horizontalVelocity, Vector3.zero, 50f * deltaTime);

            Vector3 direction = (transform.forward + transform.right * (input.x * 0.65f)).normalized;
            float speed = Vector3.Dot(horizontalVelocity, direction) < 0f ? 0f : horizontalVelocity.magnitude;
            return direction * Mathf.MoveTowards(Mathf.Max(speed, ScooterLaunch), ScooterCruise, ScooterAcceleration * deltaTime);
        }

        private void AddFootstep(Vector3 before, bool startedGrounded, bool running)
        {
            if (footstepSource == null)
                return;
            if (!controller.isGrounded)
            {
                strideTravel = 0f;
                return;
            }
            if (!startedGrounded && fallSpeed < -3.5f)
            {
                strideTravel = 0f;
                PlayFootstep(0.37f);
                return;
            }
            strideTravel += Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude;
            float stride = running ? 1.95f : 1.55f;
            if (strideTravel >= stride)
            {
                strideTravel %= stride;
                PlayFootstep(running ? 0.32f : 0.25f);
            }
        }

        private void PlayFootstep(float volume)
        {
            footstepSource.pitch = 0.94f + (stepIndex++ % 4) * 0.04f;
            footstepSource.PlayOneShot(footstep, volume);
        }

        internal Vector3 GrappleLanding(RaycastHit anchor)
        {
            if (anchor.normal.y < -0.95f)
                return anchor.point - Vector3.up * MallGrappleAnchor.Headroom;

            // Stand off the wall and keep the entire capsule between the floor and roof.
            var point = anchor.point + anchor.normal * (controller.radius + 0.14f);
            point.y = Mathf.Max(0.08f, point.y - controller.center.y);
            if (Physics.Raycast(point, Vector3.up, out var roof, MallGrappleAnchor.Headroom,
                1 << MallGrappleAnchor.CeilingLayer, QueryTriggerInteraction.Ignore))
                point.y = roof.point.y - MallGrappleAnchor.Headroom;
            return point;
        }

        internal bool StartGrapple(Vector3 point)
        {
            if (Pulling || suspended || (point - transform.position).sqrMagnitude < 1f)
                return false;

            pullPoint = point;
            pullDirection = (pullPoint - transform.position).normalized;
            // Clear shoppers early on long pulls, then descend to the wall target on approach.
            pullWaypoint = pullApproach = point;
            Vector3 aisle = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            const float ramp = 6f;
            if (aisle.sqrMagnitude > 4f * ramp * ramp)
            {
                Vector3 lead = aisle.normalized * ramp;
                pullWaypoint = transform.position + lead;
                pullApproach = point - lead;
                pullWaypoint.y = Mathf.Max(transform.position.y, 2.35f);
                pullApproach.y = Mathf.Max(point.y, 2.35f);
            }
            Pulling = true;
            jumpQueuedUntil = -1f;
            return true;
        }

        internal void ReleaseGrapple()
        {
            if (!Pulling)
                return;

            Pulling = false;
            horizontalVelocity = Vector3.ProjectOnPlane(pullDirection, Vector3.up) * runSpeed;
            fallSpeed = Mathf.Min(2f, pullDirection.y * PullSpeed * 0.2f);
        }

        internal bool BlinkToGrapple(Vector3 point)
        {
            if (Pulling || suspended || (point - transform.position).sqrMagnitude < 1f)
                return false;

            float axis = Mathf.Max(0f, controller.height * 0.5f - controller.radius);
            Vector3 center = point + transform.rotation * controller.center;
            if (Physics.CheckCapsule(center - Vector3.up * axis, center + Vector3.up * axis,
                controller.radius, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore))
                return false;

            controller.enabled = false;
            transform.position = point;
            controller.enabled = true;
            Physics.SyncTransforms();
            horizontalVelocity = Vector3.zero;
            fallSpeed = 0f;
            jumpQueuedUntil = -1f;
            return true;
        }

        private void MoveGrapple(float deltaTime)
        {
            float travel = PullSpeed * deltaTime;
            while (travel > 0.001f)
            {
                Vector3 before = transform.position;
                if ((pullWaypoint - before).sqrMagnitude <= 0.01f)
                {
                    pullWaypoint = pullApproach;
                    pullApproach = pullPoint;
                }
                Vector3 offset = pullWaypoint - before;
                float distance = Mathf.Min(Mathf.Min(travel, MaxMoveStep), offset.magnitude);
                Vector3 step = offset.normalized * distance;
                controller.Move(step);
                // Gliding just under the ceiling can register a contact without obstructing the pull.
                float progress = Vector3.Dot(transform.position - before, step);
                if ((pullPoint - transform.position).sqrMagnitude <= 0.16f ||
                    progress < step.sqrMagnitude * 0.8f)
                {
                    ReleaseGrapple();
                    break;
                }
                travel -= distance;
            }
        }

        private static void SetMouseLock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
