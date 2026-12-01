// Isolated: Battle Zone — Vehicle controller (Stage 1)
// Server-authoritative vehicle: seats, health, fuel, enter/exit and basic
// driving from the driver's input. Stage 2 adds per-vehicle physics
// (suspension, water drag, helicopter lift) and enter/exit animations.
// Inspector setup: vehicle prefab with NetworkObject + this script +
// Rigidbody (kinematic, moved by the controller) + SeatTransforms
// (seat 0 = driver, others = passengers).

using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Player;
using UnityEngine;

namespace IsolatedBattleZone.Vehicles
{
    [RequireComponent(typeof(NetworkObject))]
    public class VehicleController : NetworkBehaviour, IDamageable
    {
        [Header("Data")]
        [SerializeField] private VehicleData data;

        [Header("Seats (seat 0 = driver)")]
        [SerializeField] private Transform[] seatTransforms;

        [Header("Movement")]
        [SerializeField] private float reverseSpeedFactor = 0.4f;

        [Networked]
        public float Health { get; set; }

        [Networked]
        public float Fuel { get; set; }

        [Networked, Capacity(6)]
        public NetworkArray<int> SeatActorIds { get; }

        [Networked]
        public float Speed { get; set; }

        public bool IsAlive => Health > 0f;
        public VehicleData Data => data;
        public bool HasDriver => SeatActorIds[0] != 0;

        private float _steerInput;
        private float _throttleInput;

        public override void Spawned()
        {
            if (Object.HasStateAuthority && data != null)
            {
                Health = data.MaxHealth;
                Fuel = data.MaxFuel;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority) return;
            if (!IsAlive || Fuel <= 0f) return;
            if (!HasDriver) return;

            // Read the driver's input.
            var driver = FindDriverController();
            if (driver == null) return;
            if (!driver.GetInput(out PlayerInputData input)) return;

            _throttleInput = input.Move.y;
            _steerInput = input.Move.x;

            float targetSpeed = _throttleInput * data.TopSpeed;
            if (_throttleInput < 0f) targetSpeed *= reverseSpeedFactor;
            Speed = Mathf.MoveTowards(Speed, targetSpeed, data.Acceleration * Runner.DeltaTime);

            transform.Rotate(Vector3.up, _steerInput * data.TurnSpeed * Runner.DeltaTime *
                Mathf.Sign(Speed));
            transform.position += transform.forward * Speed * Runner.DeltaTime;

            Fuel = Mathf.Max(0f, Fuel - data.FuelBurnPerSecond * Runner.DeltaTime);
            if (Fuel <= 0f) Speed = 0f;
        }

        // ---------------------------------------------------------------- seats

        public bool TryEnter(GameObject player)
        {
            if (!Object.HasStateAuthority) return false;
            var pc = player.GetComponent<PlayerController>();
            if (pc == null) return false;

            for (int i = 0; i < seatTransforms.Length && i < SeatActorIds.Length; i++)
            {
                if (SeatActorIds[i] == 0)
                {
                    SeatActorIds.Set(i, pc.Object.InputAuthority.PlayerId);
                    pc.SetMovementState(MovementState.Driving);
                    player.transform.SetParent(seatTransforms[i]);
                    player.transform.localPosition = Vector3.zero;
                    return true;
                }
            }
            return false;
        }

        public void Exit(GameObject player)
        {
            if (!Object.HasStateAuthority) return;
            var pc = player.GetComponent<PlayerController>();
            if (pc == null) return;

            for (int i = 0; i < SeatActorIds.Length; i++)
            {
                if (SeatActorIds[i] == pc.Object.InputAuthority.PlayerId)
                {
                    SeatActorIds.Set(i, 0);
                    player.transform.SetParent(null);
                    player.transform.position = transform.position + transform.right * 2f;
                    pc.SetMovementState(MovementState.Idle);
                    return;
                }
            }
        }

        private PlayerController FindDriverController()
        {
            int driverId = SeatActorIds[0];
            if (driverId == 0) return null;
            foreach (var pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (pc.Object.InputAuthority.PlayerId == driverId)
                    return pc;
            }
            return null;
        }

        // ---------------------------------------------------------------- damage

        public void ApplyDamage(DamageInfo damage)
        {
            if (!Object.HasStateAuthority) return;
            Health -= damage.Amount;
            if (Health <= 0f)
            {
                Health = 0f;
                OnDestroyed();
            }
        }

        private void OnDestroyed()
        {
            // Eject all occupants, then let the explosion / wreck handling
            // (Stage 2) take over. For Stage 1 the vehicle becomes a wreck.
            for (int i = 0; i < SeatActorIds.Length; i++)
                SeatActorIds.Set(i, 0);
            Speed = 0f;
        }

        public void Refuel(float amount)
        {
            if (!Object.HasStateAuthority || data == null) return;
            Fuel = Mathf.Min(data.MaxFuel, Fuel + amount);
        }
    }
}
