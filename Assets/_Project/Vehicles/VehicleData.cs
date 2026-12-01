// Isolated: Battle Zone — Vehicle data (ScriptableObject)
// One VehicleData asset per vehicle type. Stage 1 covers data + the
// enter/exit/seat/health/fuel contract; full driving physics and the
// helicopter flight model land in Stage 2.
// Inspector setup: Right-click > Create > Isolated > Vehicle Data.

using UnityEngine;

namespace IsolatedBattleZone.Vehicles
{
    public enum VehicleType
    {
        SUV,
        Motorcycle,
        ArmoredTruck,
        Boat,
        Helicopter
    }

    [CreateAssetMenu(menuName = "Isolated/Vehicle Data", fileName = "VehicleData")]
    public class VehicleData : ScriptableObject
    {
        [Header("Identity")]
        public VehicleType Type = VehicleType.SUV;
        public string DisplayName = "Ridge SUV";

        [Header("Stats")]
        public float MaxHealth = 1000f;
        public float MaxFuel = 100f;
        public float TopSpeed = 28f;        // m/s
        public float Acceleration = 12f;    // m/s^2
        public float TurnSpeed = 1.8f;      // rad/s
        public int Seats = 5;               // seat 0 = driver

        [Header("Fuel")]
        public float FuelBurnPerSecond = 0.4f;
        public float FuelBurnWhileBoosting = 1.2f;

        [Header("Presentation (Editor-assigned)")]
        public GameObject VehiclePrefab;
        public AudioClip EngineSound;
    }
}
