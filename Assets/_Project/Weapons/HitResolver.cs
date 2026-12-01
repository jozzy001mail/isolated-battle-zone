// Isolated: Battle Zone — Hit resolver
// Pure functions: no Unity state, no randomness outside the deterministic
// spread helper. Used by WeaponController on the StateAuthority.

using IsolatedBattleZone.Core;
using UnityEngine;

namespace IsolatedBattleZone.Weapons
{
    public static class HitResolver
    {
        /// <summary>Resolve a raycast hit into a HitInfo. Headshots are detected
        /// by a collider tagged "Head" or carrying a HeadHitbox component.</summary>
        public static HitInfo ResolveRaycast(Ray ray, float maxDistance, LayerMask hitMask)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitMask))
                return HitInfo.Miss;

            bool headshot = hit.collider.CompareTag("Head") ||
                            hit.collider.GetComponent<HeadHitbox>() != null;

            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();

            return new HitInfo
            {
                DidHit = true,
                Point = hit.point,
                Normal = hit.normal,
                Distance = hit.distance,
                IsHeadshot = headshot,
                HitObject = hit.collider.gameObject,
                Damageable = damageable
            };
        }

        /// <summary>Deterministic spread offset. Fusion simulation must be
        /// deterministic, so spread uses a hash of (tick, shooter, shot index)
        /// instead of UnityEngine.Random.</summary>
        public static Vector2 DeterministicSpreadOffset(int tick, int shooterActorId, int shotIndex, float spreadDegrees)
        {
            uint seed = (uint)(tick * 73856093 ^ shooterActorId * 19349663 ^ shotIndex * 83492791);
            // xorshift32
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            float u = (seed & 0xFFFFFF) / (float)0xFFFFFF;
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            float v = (seed & 0xFFFFFF) / (float)0xFFFFFF;
            float angle = u * Mathf.PI * 2f;
            float radius = Mathf.Sqrt(v) * spreadDegrees;
            return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }

        /// <summary>Apply a spread offset (degrees) to a firing direction.</summary>
        public static Vector3 ApplySpread(Vector3 direction, Vector2 offsetDegrees)
        {
            Quaternion yaw = Quaternion.AngleAxis(offsetDegrees.x, Vector3.up);
            Quaternion pitch = Quaternion.AngleAxis(offsetDegrees.y, Vector3.right);
            return (yaw * pitch * direction).normalized;
        }
    }

    /// <summary>Marker component for head hitboxes. Attach to the head collider
    /// of the player prefab; the tag "Head" works too.</summary>
    public class HeadHitbox : MonoBehaviour { }
}
