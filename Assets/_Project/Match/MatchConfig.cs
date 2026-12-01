// Isolated: Battle Zone — Match config (ScriptableObject)
// Tunable match parameters. One asset per mode (e.g. Solo, Squads).
// Inspector setup: Right-click > Create > Isolated > Match Config.

using UnityEngine;

namespace IsolatedBattleZone.Match
{
    [CreateAssetMenu(menuName = "Isolated/Match Config", fileName = "MatchConfig")]
    public class MatchConfig : ScriptableObject
    {
        [Header("Players")]
        public int MaxPlayers = 100;
        public int MinPlayersToStart = 2;

        [Header("Phase durations (seconds)")]
        public float LobbyDuration = 30f;
        public float AircraftDuration = 45f;
        public float ParachuteDuration = 20f;
        public float VictoryDuration = 10f;
        public float ResultsDuration = 15f;

        [Header("Aircraft")]
        public Vector3 FlightPathStart = new Vector3(-900f, 300f, 0f);
        public Vector3 FlightPathEnd = new Vector3(900f, 300f, 0f);

        [Header("Squads")]
        public int SquadSize = 4;
        public bool SquadsEnabled = true;
    }
}
