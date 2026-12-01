// Isolated: Battle Zone — Fusion network input
// The single input struct every client sends to the server each tick.
// Photon Fusion requires INetworkInput structs to be blittable: only
// Vector2 / NetworkButtons / primitives are used here.
// Button indices are constants so input providers (touch UI, keyboard)
// and the controller agree on meaning without magic numbers.

using Fusion;
using UnityEngine;

namespace IsolatedBattleZone.Player
{
    public struct PlayerInputData : INetworkInput
    {
        /// <summary>Movement stick: x = strafe (-1..1), y = forward (-1..1).</summary>
        public Vector2 Move;

        /// <summary>Look delta this tick (screen-space, already sensitivity-scaled).</summary>
        public Vector2 Look;

        /// <summary>Packed button state. See the constants below.</summary>
        public NetworkButtons Buttons;

        /// <summary>Mouse wheel / weapon-cycle delta. -1, 0 or 1.</summary>
        public sbyte WeaponCycle;

        // Button indices (NetworkButtons supports 32 bits).
        public const int Jump = 0;
        public const int Fire = 1;
        public const int Aim = 2;        // ADS (hold)
        public const int Crouch = 3;     // toggle crouch
        public const int Sprint = 4;     // hold
        public const int Reload = 5;
        public const int Interact = 6;
        public const int Slide = 7;      // press while sprinting
        public const int Prone = 8;      // toggle prone
        public const int Melee = 9;
        public const int SwitchWeapon = 10; // press + WeaponCycle direction
        public const int Revive = 11;    // hold near a downed squadmate
        public const int Parachute = 12; // press to deploy / cut away
        public const int EnterVehicle = 13;
    }
}
