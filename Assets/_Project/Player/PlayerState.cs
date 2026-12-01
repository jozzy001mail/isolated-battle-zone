// Isolated: Battle Zone — Player state enums
// Single source of truth for movement and life states. The controller owns
// transitions; the HUD, camera and weapon systems only read these.

namespace IsolatedBattleZone.Player
{
    public enum MovementState
    {
        Idle,
        Walking,
        Sprinting,
        Crouching,
        Sliding,
        Prone,
        Jumping,
        Falling,
        Swimming,
        Climbing,
        Vaulting,
        Parachuting,
        InAircraft,
        Driving,
        Downed,
        Dead
    }

    public enum PlayerLifeState
    {
        Alive,
        Downed,
        Eliminated,
        Spectating
    }
}
