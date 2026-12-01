// Isolated: Battle Zone — Match manager (state machine)
// Server-authoritative Battle Royale flow:
//   Lobby -> Aircraft -> Parachute -> Combat -> FinalCircle -> Victory -> Results -> Lobby
// The manager owns the phase timer, the alive count, the aircraft flight
// path and the win condition. The safe zone, loot spawner and HUD listen
// to OnMatchStateChanged.
// Inspector setup: a GameObject in the map scene with this script.
// Assign MatchConfig, SafeZoneController, LootSpawner and PlayerSpawner.

using System.Collections.Generic;
using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Loot;
using IsolatedBattleZone.Player;
using IsolatedBattleZone.SafeZone;
using UnityEngine;

namespace IsolatedBattleZone.Match
{
    [RequireComponent(typeof(NetworkObject))]
    public class MatchManager : NetworkBehaviour
    {
        [Header("Config")]
        [SerializeField] private MatchConfig config;

        [Header("Systems")]
        [SerializeField] private SafeZoneController safeZone;
        [SerializeField] private LootSpawner lootSpawner;
        [SerializeField] private Multiplayer.PlayerSpawner playerSpawner;

        [Header("Aircraft visual (Editor-assigned)")]
        [SerializeField] private Transform aircraftVisual;

        [Networked, OnChangedRender(nameof(OnStateChangedRender))]
        public MatchState State { get; set; }

        [Networked]
        public TickTimer StateTimer { get; set; }

        [Networked]
        public int AliveCount { get; set; }

        [Networked]
        public NetworkString<_32> WinnerName { get; set; }

        private float _flightT;

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
                SetState(MatchState.Lobby, config != null ? config.LobbyDuration : 30f);
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority) return;

            switch (State)
            {
                case MatchState.Lobby:
                    if (StateTimer.Expired(Runner) && Runner.ActivePlayersCount() >= MinPlayers())
                        StartAircraftPhase();
                    break;

                case MatchState.Aircraft:
                    UpdateAircraft();
                    if (StateTimer.Expired(Runner))
                        SetState(MatchState.Parachute, config.ParachuteDuration);
                    break;

                case MatchState.Parachute:
                    if (StateTimer.Expired(Runner))
                        StartCombatPhase();
                    break;

                case MatchState.Combat:
                    RecountAlive();
                    if (AliveCount <= 1)
                        EndMatch();
                    else if (safeZone != null && safeZone.IsFinalPhase)
                        SetState(MatchState.FinalCircle, 0f);
                    break;

                case MatchState.FinalCircle:
                    RecountAlive();
                    if (AliveCount <= 1)
                        EndMatch();
                    break;

                case MatchState.Victory:
                    if (StateTimer.Expired(Runner))
                        SetState(MatchState.Results, config.ResultsDuration);
                    break;

                case MatchState.Results:
                    if (StateTimer.Expired(Runner))
                        ReturnToLobby();
                    break;
            }
        }

        // ---------------------------------------------------------------- phases

        private void StartAircraftPhase()
        {
            _flightT = 0f;
            // Place every alive player in the aircraft.
            foreach (var player in Runner.ActivePlayers)
            {
                var obj = Runner.GetPlayerObject(player);
                var controller = obj?.GetComponent<PlayerController>();
                controller?.EnterAircraft(config.FlightPathStart);
            }
            SetState(MatchState.Aircraft, config.AircraftDuration);
        }

        private void UpdateAircraft()
        {
            float duration = Mathf.Max(1f, config.AircraftDuration);
            _flightT = Mathf.Clamp01(_flightT + Runner.DeltaTime / duration);
            Vector3 pos = Vector3.Lerp(config.FlightPathStart, config.FlightPathEnd, _flightT);
            if (aircraftVisual != null)
                aircraftVisual.position = pos;

            // Players ride the aircraft; anyone who already jumped falls free.
            foreach (var player in Runner.ActivePlayers)
            {
                var obj = Runner.GetPlayerObject(player);
                var controller = obj?.GetComponent<PlayerController>();
                if (controller == null || controller.State != MovementState.InAircraft) continue;
                controller.GetComponent<NetworkCharacterController>()?.TeleportToPosition(pos);

                // Auto-jump at the end of the flight path.
                if (_flightT >= 1f)
                    controller.JumpFromAircraft();
            }
        }

        private void StartCombatPhase()
        {
            lootSpawner?.SpawnInitialLoot();
            safeZone?.StartZone();
            SetState(MatchState.Combat, 0f);
        }

        private void EndMatch()
        {
            // Winner: the last alive player (or the last alive squad in squads).
            string winner = "—";
            foreach (var player in Runner.ActivePlayers)
            {
                var obj = Runner.GetPlayerObject(player);
                var health = obj?.GetComponent<PlayerHealth>();
                if (health != null && health.LifeState == PlayerLifeState.Alive)
                {
                    winner = health.name;
                    break;
                }
            }
            WinnerName = winner;
            GameEvents.RaiseMatchEnded(winner, false);
            SetState(MatchState.Victory, config.VictoryDuration);
        }

        private void ReturnToLobby()
        {
            // Reset every player for the next match and go back to the lobby.
            foreach (var player in Runner.ActivePlayers)
            {
                var obj = Runner.GetPlayerObject(player);
                obj?.GetComponent<PlayerHealth>()?.ResetForNewMatch();
            }
            safeZone?.ResetZone();
            SetState(MatchState.Lobby, config.LobbyDuration);
        }

        // ---------------------------------------------------------------- helpers

        private void SetState(MatchState state, float durationSeconds)
        {
            State = state;
            StateTimer = durationSeconds > 0f
                ? TickTimer.CreateFromSeconds(Runner, durationSeconds)
                : default;
            GameEvents.RaiseMatchStateChanged(state);
        }

        private int MinPlayers() => config != null ? config.MinPlayersToStart : 2;

        private void RecountAlive()
        {
            int alive = 0;
            foreach (var player in Runner.ActivePlayers)
            {
                var obj = Runner.GetPlayerObject(player);
                var health = obj?.GetComponent<PlayerHealth>();
                if (health != null &&
                    (health.LifeState == PlayerLifeState.Alive ||
                     health.LifeState == PlayerLifeState.Downed))
                    alive++;
            }
            if (alive != AliveCount)
            {
                AliveCount = alive;
                GameEvents.RaiseAliveCountChanged(alive);
            }
        }

        private void OnStateChangedRender()
        {
            GameEvents.RaiseMatchStateChanged(State);
        }
    }

    internal static class RunnerExtensions
    {
        public static int ActivePlayersCount(this NetworkRunner runner)
        {
            int n = 0;
            foreach (var _ in runner.ActivePlayers) n++;
            return n;
        }
    }
}
