// Isolated: Battle Zone — Core damage data
// Plain data structs shared by the weapon, player-health and anti-cheat systems.

using UnityEngine;

namespace IsolatedBattleZone.Core
{
    public enum DamageType
    {
        Bullet,
        Melee,
        Explosion,
        Fall,
        Zone,       // Safe-zone damage (ignores armor)
        Vehicle,
        Fire
    }

    /// <summary>Everything a damage event needs to carry. Created by the weapon
    /// hit resolver and consumed by PlayerHealth / VehicleController.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public DamageType Type;
        public Vector3 HitPoint;
        public Vector3 HitDirection;
        public bool IsHeadshot;
        public GameObject Attacker;
        public int AttackerActorId;
        public int WeaponId;
        public float Distance;

        public DamageInfo(float amount, DamageType type, Vector3 hitPoint,
            Vector3 hitDirection, bool isHeadshot, GameObject attacker,
            int attackerActorId, int weaponId, float distance)
        {
            Amount = amount;
            Type = type;
            HitPoint = hitPoint;
            HitDirection = hitDirection;
            IsHeadshot = isHeadshot;
            Attacker = attacker;
            AttackerActorId = attackerActorId;
            WeaponId = weaponId;
            Distance = distance;
        }
    }

    /// <summary>Result of a weapon raycast, before damage is applied.</summary>
    public struct HitInfo
    {
        public bool DidHit;
        public Vector3 Point;
        public Vector3 Normal;
        public float Distance;
        public bool IsHeadshot;
        public GameObject HitObject;
        public IDamageable Damageable;

        public static HitInfo Miss => new HitInfo { DidHit = false };
    }
}
