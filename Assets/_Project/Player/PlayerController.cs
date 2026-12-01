// Isolated: Battle Zone — Networked third-person player controller
// Photon Fusion 2, server-authoritative movement.
// The client sends PlayerInputData each tick; the StateAuthority simulates
// movement with Fusion's NetworkCharacterController and replicates the
// result. All state transitions (slide, prone, swim, vault, parachute)
// are decided on the server so a modified client cannot invent movement.
//
// Inspector setup (see README):
//   - Player prefab: NetworkObject + NetworkCharacterController + this script
//     + PlayerHealth + PlayerInventory + WeaponController + PlayerInteraction.
//   - Assign the third-person CameraRig (child) and the Head transform.
//   - WaterLevel / VaultLayer / GroundLayer are set by the map (MatchManager).

using Fusion;
using IsolatedBattleZone.AntiCheat;
using IsolatedBattleZone.Core;
using UnityEngine;

namespace IsolatedBattleZone.Player
{
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(NetworkCharacterController))]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerController : NetworkBehaviour
    {
        [Header("Movement speeds (m/s)")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 7.0f;
        [SerializeField] private float crouchSpeed = 2.2f;
        [SerializeField] private float proneSpeed = 1.1f;
        [SerializeField] private float swimSpeed = 2.6f;
        [SerializeField] private float adsMoveMultiplier = 0.55f;

        [Header("Jump / slide / vault")]
        [SerializeField] private float slideDuration = 0.8f;
        [SerializeField] private float slideSpeed = 9.5f;
        [SerializeField] private float vaultCheckDistance = 1.1f;
        [SerializeField] private float vaultHeight = 1.6f;
        [SerializeField] private float vaultDuration = 0.35f;

        [Header("Parachute")]
        [SerializeField] private float parachuteFallSpeed = 6f;
        [SerializeField] private float parachuteSteerSpeed = 8f;
        [SerializeField] private float freefallSpeed = 55f;
        [SerializeField] private float autoDeployAltitude = 120f;

        [Header("World")]
        [SerializeField] private float waterLevel = -2f;
        [SerializeField] private LayerMask groundLayer = ~0;
        [SerializeField] private LayerMask vaultLayer = ~0;

        [Header("References")]
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform cameraRig;

        // --- Networked state ---
        [Networked]
        public MovementState State { get; set; }

        [Networked]
        public int SquadId { get; set; }

        [Networked]
        public float AimYaw { get; set; }

        [Networked]
        public float AimPitch { get; set; }

        [Networked]
        public bool IsParachuteOpen { get; set; }

        [Networked]
        public TickTimer SlideTimer { get; set; }

        [Networked]
        public TickTimer VaultTimer { get; set; }

        // --- Local (non-networked) ---
        private NetworkCharacterController _cc;
        private PlayerHealth _health;
        private Weapons.WeaponController _weapon;
        private Vector3 _vaultStart;
        private Vector3 _vaultTarget;
        private Vector3 _lastValidatedPosition;
        private float _lastValidationTime;

        public bool IsAiming { get; private set; }
        public float CurrentSpeed { get; private set; }

        public override void Spawned()
        {
            _cc = GetComponent<NetworkCharacterController>();
            _health = GetComponent<PlayerHealth>();
            _weapon = GetComponent<Weapons.WeaponController>();
            _lastValidatedPosition = transform.position;
            if (Object.HasStateAuthority)
                State = MovementState.Idle;
        }

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out PlayerInputData input))
                return;

            // Dead / downed players do not move.
            if (_health != null &&
                (_health.LifeState == PlayerLifeState.Eliminated ||
                 _health.LifeState == PlayerLifeState.Spectating))
            {
                State = MovementState.Dead;
                return;
            }

            if (_health != null && _health.LifeState == PlayerLifeState.Downed)
            {
                State = MovementState.Downed;
                return;
            }

            // --- Look ---
            AimYaw += input.Look.x;
            AimPitch = Mathf.Clamp(AimPitch - input.Look.y, -89f, 89f);

            // --- State transitions from input ---
            UpdateMovementState(input);

            // --- Move ---
            Vector3 velocity = ComputeVelocity(input);
            CurrentSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            _cc.Move(velocity);

            // --- Jump ---
            if (input.Buttons.IsSet(PlayerInputData.Jump) && _cc.Grounded &&
                State != MovementState.Swimming && State != MovementState.Parachuting)
            {
                _cc.Jump();
                State = MovementState.Jumping;
            }

            // --- Server-side movement validation (anti-cheat hook) ---
            if (Object.HasStateAuthority)
                ValidateMovement();
        }

        private void UpdateMovementState(PlayerInputData input)
        {
            bool moving = input.Move.sqrMagnitude > 0.01f;
            bool sprintHeld = input.Buttons.IsSet(PlayerInputData.Sprint);
            bool crouchPressed = input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Crouch);
            bool pronePressed = input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Prone);
            bool slidePressed = input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Slide);
            bool parachutePressed = input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Parachute);

            IsAiming = input.Buttons.IsSet(PlayerInputData.Aim) && _weapon != null && _weapon.CanAim();

            // In water.
            if (transform.position.y < waterLevel && State != MovementState.Parachuting)
            {
                State = MovementState.Swimming;
                return;
            }

            // Parachute deploy / cutaway (only while falling from the aircraft).
            if (parachutePressed && (State == MovementState.Falling || State == MovementState.InAircraft))
            {
                IsParachuteOpen = !IsParachuteOpen;
                State = IsParachuteOpen ? MovementState.Parachuting : MovementState.Falling;
                return;
            }
            if (State == MovementState.Parachuting && _cc.Grounded)
            {
                IsParachuteOpen = false;
                State = MovementState.Idle;
                return;
            }
            if (State == MovementState.Parachuting) return;
            if (State == MovementState.InAircraft) return;

            // Auto-deploy the parachute close to the ground so players cannot
            // free-fall into the map.
            if (State == MovementState.Falling && transform.position.y < autoDeployAltitude && !IsParachuteOpen)
            {
                IsParachuteOpen = true;
                State = MovementState.Parachuting;
                return;
            }

            // Slide: sprint + slide input, only while grounded and moving.
            if (slidePressed && State == MovementState.Sprinting && _cc.Grounded)
            {
                State = MovementState.Sliding;
                SlideTimer = TickTimer.CreateFromSeconds(Runner, slideDuration);
                return;
            }
            if (State == MovementState.Sliding)
            {
                if (SlideTimer.Expired(Runner))
                    State = moving ? MovementState.Walking : MovementState.Idle;
                return;
            }

            // Vault: forward obstacle at waist height, clear space above it.
            if (input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Jump) &&
                State != MovementState.Jumping && TryStartVault())
                return;

            // Prone / crouch toggles.
            if (pronePressed)
            {
                State = State == MovementState.Prone ? MovementState.Idle : MovementState.Prone;
                return;
            }
            if (crouchPressed)
            {
                State = State == MovementState.Crouching ? MovementState.Idle : MovementState.Crouching;
                return;
            }

            // Falling / grounded states.
            if (!_cc.Grounded)
            {
                State = MovementState.Falling;
                return;
            }
            if (State == MovementState.Falling || State == MovementState.Jumping)
                State = MovementState.Idle;

            if (State == MovementState.Prone || State == MovementState.Crouching)
                return; // toggles above handle exit

            if (!moving) { State = MovementState.Idle; return; }
            State = (sprintHeld && input.Move.y > 0.1f && !IsAiming)
                ? MovementState.Sprinting
                : MovementState.Walking;
        }

        private Vector3 ComputeVelocity(PlayerInputData input)
        {
            // Movement is camera-relative (third person).
            Quaternion yaw = Quaternion.Euler(0f, AimYaw, 0f);
            Vector3 wishDir = yaw * new Vector3(input.Move.x, 0f, input.Move.y);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            float speed = State switch
            {
                MovementState.Sprinting => sprintSpeed,
                MovementState.Crouching => crouchSpeed,
                MovementState.Prone => proneSpeed,
                MovementState.Swimming => swimSpeed,
                MovementState.Sliding => slideSpeed,
                MovementState.Parachuting => parachuteSteerSpeed,
                _ => walkSpeed
            };

            if (IsAiming) speed *= adsMoveMultiplier;

            Vector3 velocity = wishDir * speed;

            if (State == MovementState.Parachuting)
            {
                // Parachute: capped descent, steerable horizontally.
                velocity.y = -parachuteFallSpeed;
            }
            else if (State == MovementState.Falling && !IsParachuteOpen)
            {
                // Freefall: keep horizontal steering, let the character
                // controller apply gravity; cap the fall speed.
                velocity.y = Mathf.Max(_cc.Velocity.y, -freefallSpeed);
            }
            else if (State == MovementState.Swimming)
            {
                // Buoyancy: hold jump to rise, otherwise sink slowly.
                velocity.y = input.Buttons.IsSet(PlayerInputData.Jump) ? 2f : -0.5f;
            }
            else if (State == MovementState.Vaulting)
            {
                // Vault: lerp from the ledge base to the ledge top over the timer.
                float t = 1f - VaultTimer.RemainingTime(Runner).GetValueOrDefault(0f) / vaultDuration;
                Vector3 target = Vector3.Lerp(_vaultStart, _vaultTarget, Mathf.Clamp01(t));
                velocity = (target - transform.position) / Runner.DeltaTime;
                if (VaultTimer.Expired(Runner))
                    State = MovementState.Idle;
            }

            return velocity;
        }

        private bool TryStartVault()
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            Vector3 forward = Quaternion.Euler(0f, AimYaw, 0f) * Vector3.forward;
            if (!Physics.Raycast(origin, forward, out RaycastHit hit, vaultCheckDistance, vaultLayer))
                return false;

            // The obstacle must be low enough to climb and have free space above it.
            if (hit.point.y - transform.position.y > vaultHeight)
                return false;
            Vector3 aboveLedge = hit.point + Vector3.up * 1.2f;
            if (Physics.Raycast(aboveLedge, forward, 0.6f, vaultLayer))
                return false;

            _vaultStart = transform.position;
            _vaultTarget = hit.point + forward * 0.7f + Vector3.up * 0.15f;
            VaultTimer = TickTimer.CreateFromSeconds(Runner, vaultDuration);
            State = MovementState.Vaulting;
            return true;
        }

        // ---------------------------------------------------------------- hooks

        /// <summary>Called by MatchManager to place the player in the aircraft.</summary>
        public void EnterAircraft(Vector3 position)
        {
            if (!Object.HasStateAuthority) return;
            _cc.TeleportToPosition(position);
            State = MovementState.InAircraft;
            IsParachuteOpen = false;
        }

        /// <summary>Called when the player jumps from the aircraft.</summary>
        public void JumpFromAircraft()
        {
            if (!Object.HasStateAuthority) return;
            State = MovementState.Falling;
        }

        public void SetMovementState(MovementState state)
        {
            if (Object.HasStateAuthority)
                State = state;
        }

        public void OnEliminated()
        {
            // Hook for the PlayerSpawner / MatchManager: the local client is
            // switched to spectate there. The authoritative alive count is
            // recomputed by MatchManager from player LifeStates, and the
            // elimination event was already raised by PlayerHealth.
        }

        private void ValidateMovement()
        {
            float dt = Time.time - _lastValidationTime;
            if (dt <= 0f) return;
            _lastValidationTime = Time.time;

            if (!ServerValidation.ValidateMovement(Object.InputAuthority, _lastValidatedPosition,
                    transform.position, dt, MaxAllowedSpeed()))
            {
                // Snap the player back to the last valid position.
                _cc.TeleportToPosition(_lastValidatedPosition);
            }
            else
            {
                _lastValidatedPosition = transform.position;
            }
        }

        private float MaxAllowedSpeed()
        {
            return State switch
            {
                MovementState.Sprinting => sprintSpeed * 1.25f,
                MovementState.Sliding => slideSpeed * 1.25f,
                MovementState.Parachuting => parachuteSteerSpeed * 1.5f,
                MovementState.Falling => freefallSpeed * 1.1f,
                _ => walkSpeed * 1.5f
            };
        }

        // Fusion stores the previous tick's buttons; NetworkButtons.WasPressed
        // needs them. Kept locally per simulation tick.
        private NetworkButtons PreviousButtons
        {
            get
            {
                // Fusion exposes the previous input through GetInput history; for
                // clarity this controller keeps the last tick's buttons itself.
                return _previousButtons;
            }
        }

        private NetworkButtons _previousButtons;

        public override void Render()
        {
            // Cache buttons after the simulation tick so WasPressed() works next tick.
            if (GetInput(out PlayerInputData input))
                _previousButtons = input.Buttons;
        }
    }
}
