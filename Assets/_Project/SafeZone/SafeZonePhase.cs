// Isolated: Battle Zone — Safe-zone phase data
// One entry per shrink phase. The controller walks this list in order:
// warn -> shrink -> wait, then the next phase. Damage per second rises
// every phase so the endgame forces fights.

using System;

namespace IsolatedBattleZone.SafeZone
{
    [Serializable]
    public struct SafeZonePhase
    {
        [Tooltip("Seconds of warning before this phase starts shrinking.")]
        public float WarningTime;

        [Tooltip("Seconds the circle takes to shrink to its new size.")]
        public float ShrinkTime;

        [Tooltip("Seconds the circle holds still before the next warning.")]
        public float WaitTime;

        [Tooltip("Radius multiplier applied to the current radius (0.5 = half).")]
        public float ShrinkFactor;

        [Tooltip("Damage per second to players outside the zone during this phase.")]
        public float DamagePerSecond;

        public SafeZonePhase(float warning, float shrink, float wait, float factor, float dps)
        {
            WarningTime = warning;
            ShrinkTime = shrink;
            WaitTime = wait;
            ShrinkFactor = factor;
            DamagePerSecond = dps;
        }
    }
}
