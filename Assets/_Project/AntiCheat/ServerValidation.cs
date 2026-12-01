// Isolated: Battle Zone — Server validation (anti-cheat)
// Server-side only. Every check returns false when the client's claim is
// impossible, and reports the failure through GameEvents so the server can
// log, warn or kick. The checks are deliberately conservative (generous
// tolerances) so lag never flags a legitimate player.
// Called from: PlayerController (movement), WeaponController (fire rate),
// PlayerHealth via HitResolver (damage), PlayerInventory (inventory).

using IsolatedBattleZone.Core;
using IsolatedBattleZone.Weapons;
using UnityEngine;

namespace IsolatedBattleZone.AntiCheat
{
    public static class ServerValidation
    {
        private const float MovementTolerance = 1.5f;  // extra metres allowed for lag
        private const float FireRateTolerance = 0.85f; // 15% faster than spec still passes
        private const float DamageTolerance = 1.05f;   // 5% over max possible still passes

        /// <summary>Movement: the player cannot have moved further than their
        /// max speed allows in the elapsed time.</summary>
        public static bool ValidateMovement(Fusion.PlayerRef actor, Vector3 from, Vector3 to,
            float deltaTime, float maxSpeed)
        {
            if (deltaTime <= 0f) return true;
            float distance = Vector3.Distance(from, to);
            float allowed = maxSpeed * deltaTime + MovementTolerance;
            if (distance <= allowed) return true;

            GameEvents.RaiseCheatDetected(actor.PlayerId,
                $"Impossible movement: {distance:F1}m in {deltaTime:F2}s (max {allowed:F1}m)");
            return false;
        }

        /// <summary>Fire rate: shots cannot come faster than the weapon's
        /// fire rate allows (ticks are Fusion simulation ticks).</summary>
        public static bool ValidateFireRate(int actorId, int weaponId, int lastShotTick,
            int currentTick, int tickRate)
        {
            WeaponData data = WeaponDatabase.GetWeaponData(weaponId);
            if (data == null) return false;
            int minTicks = Mathf.Max(1, Mathf.RoundToInt(
                tickRate / Mathf.Max(0.01f, data.FireRate) * FireRateTolerance));
            if (currentTick - lastShotTick < minTicks)
            {
                GameEvents.RaiseCheatDetected(actorId,
                    $"Fire-rate manipulation: weapon {data.DisplayName} fired after " +
                    $"{currentTick - lastShotTick} ticks (min {minTicks})");
                return false;
            }
            return true;
        }

        /// <summary>Damage: a single hit cannot exceed the weapon's max damage
        /// at that distance (with headshot multiplier) plus tolerance.</summary>
        public static bool ValidateDamage(int actorId, int weaponId, float damage,
            float distance, bool headshot)
        {
            WeaponData data = WeaponDatabase.GetWeaponData(weaponId);
            if (data == null) return false;
            float maxPossible = data.DamageAt(distance, headshot) * data.PelletCount * DamageTolerance;
            if (damage <= maxPossible) return true;

            GameEvents.RaiseCheatDetected(actorId,
                $"Damage manipulation: {damage:F1} with {data.DisplayName} at {distance:F0}m " +
                $"(max {maxPossible:F1})");
            return false;
        }

        /// <summary>Inventory: the backpack cannot hold more items than its slots allow.</summary>
        public static bool ValidateInventory(int actorId, int itemCount, int maxSlots)
        {
            if (itemCount <= maxSlots) return true;
            GameEvents.RaiseCheatDetected(actorId,
                $"Invalid inventory: {itemCount} items, max {maxSlots} slots");
            return false;
        }

        /// <summary>Teleport check: a single position update cannot jump further
        /// than the map allows without a legitimate teleport (aircraft, respawn).</summary>
        public static bool ValidateTeleport(int actorId, Vector3 from, Vector3 to, float maxJumpDistance)
        {
            float distance = Vector3.Distance(from, to);
            if (distance <= maxJumpDistance) return true;
            GameEvents.RaiseCheatDetected(actorId,
                $"Teleport: jumped {distance:F0}m in one update (max {maxJumpDistance:F0}m)");
            return false;
        }
    }
}
