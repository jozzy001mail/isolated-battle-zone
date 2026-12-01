// Isolated: Battle Zone — Game event bus
// A lightweight static event bus for cross-system communication.
// Networked state still lives on NetworkBehaviours; these events are the
// LOCAL notification layer (HUD, audio, kill feed, analytics) and fire on
// every client that observes the change. No system may call these events
// to change game state — only to report that state changed.

using System;
using UnityEngine;

namespace IsolatedBattleZone.Core
{
    public static class GameEvents
    {
        // --- Match ---
        /// <summary>Fired when MatchManager changes phase. Args: new state.</summary>
        public static event Action<Match.MatchState> OnMatchStateChanged;

        /// <summary>Fired when the alive-player count changes. Args: alive count.</summary>
        public static event Action<int> OnAliveCountChanged;

        /// <summary>Fired when a player is eliminated. Args: victim name, killer name,
        /// weapon id, was headshot, was a down (not a final elimination).</summary>
        public static event Action<string, string, int, bool, bool> OnPlayerEliminated;

        /// <summary>Fired when a match ends. Args: winner name, is local player winner.</summary>
        public static event Action<string, bool> OnMatchEnded;

        // --- Safe zone ---
        /// <summary>Fired when the zone centre / radius changes. Args: centre, radius.</summary>
        public static event Action<Vector3, float> OnSafeZoneChanged;

        /// <summary>Fired when a shrink warning starts. Args: seconds until shrink.</summary>
        public static event Action<float> OnSafeZoneWarning;

        /// <summary>Fired when the local player is outside the safe zone.</summary>
        public static event Action<bool> OnLocalPlayerOutsideZone;

        // --- Player ---
        /// <summary>Fired when the local player's health/armor changes. Args: health, max, armor, maxArmor.</summary>
        public static event Action<float, float, float, float> OnLocalHealthChanged;

        /// <summary>Fired when the local player is downed or revived. Args: is downed.</summary>
        public static event Action<bool> OnLocalDownedChanged;

        // --- Weapons / inventory ---
        /// <summary>Fired when the local player's weapon or ammo changes.
        /// Args: weapon id, ammo in mag, reserve ammo.</summary>
        public static event Action<int, int, int> OnLocalWeaponChanged;

        /// <summary>Fired when the local player's inventory changes (UI refresh).</summary>
        public static event Action OnLocalInventoryChanged;

        /// <summary>Fired on a confirmed weapon hit (hitmarker). Args: was headshot, was elimination.</summary>
        public static event Action<bool, bool> OnHitConfirmed;

        // --- Anti-cheat ---
        /// <summary>Fired on the server when validation fails. Args: actor id, reason.</summary>
        public static event Action<int, string> OnCheatDetected;

        // --- Raise helpers (kept internal to the bus so call sites stay one-liners) ---
        public static void RaiseMatchStateChanged(Match.MatchState s) => OnMatchStateChanged?.Invoke(s);
        public static void RaiseAliveCountChanged(int n) => OnAliveCountChanged?.Invoke(n);
        public static void RaisePlayerEliminated(string victim, string killer, int weaponId, bool headshot, bool downed)
            => OnPlayerEliminated?.Invoke(victim, killer, weaponId, headshot, downed);
        public static void RaiseMatchEnded(string winner, bool localWon) => OnMatchEnded?.Invoke(winner, localWon);
        public static void RaiseSafeZoneChanged(Vector3 c, float r) => OnSafeZoneChanged?.Invoke(c, r);
        public static void RaiseSafeZoneWarning(float s) => OnSafeZoneWarning?.Invoke(s);
        public static void RaiseLocalPlayerOutsideZone(bool outside) => OnLocalPlayerOutsideZone?.Invoke(outside);
        public static void RaiseLocalHealthChanged(float h, float mh, float a, float ma)
            => OnLocalHealthChanged?.Invoke(h, mh, a, ma);
        public static void RaiseLocalDownedChanged(bool downed) => OnLocalDownedChanged?.Invoke(downed);
        public static void RaiseLocalWeaponChanged(int id, int mag, int reserve)
            => OnLocalWeaponChanged?.Invoke(id, mag, reserve);
        public static void RaiseLocalInventoryChanged() => OnLocalInventoryChanged?.Invoke();
        public static void RaiseHitConfirmed(bool headshot, bool elimination)
            => OnHitConfirmed?.Invoke(headshot, elimination);
        public static void RaiseCheatDetected(int actorId, string reason)
            => OnCheatDetected?.Invoke(actorId, reason);
    }
}
