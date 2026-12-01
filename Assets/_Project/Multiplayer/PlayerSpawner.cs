// Isolated: Battle Zone — Player spawner
// Server-side spawning and despawning. On join, the player prefab is
// spawned at a lobby spawn point with input authority for that player.
// On elimination the client is switched to spectate; on disconnect the
// object is despawned.
// Inspector setup: child of the NetworkGameManager GameObject. Assign the
// PlayerPrefab (NetworkObject + PlayerController + PlayerHealth +
// PlayerInventory + WeaponController + PlayerInteraction) and the
// LobbySpawnPoints (empty transforms in the lobby area).

using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace IsolatedBattleZone.Multiplayer
{
    public class PlayerSpawner : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private NetworkObject playerPrefab;

        [Header("Spawn points")]
        [SerializeField] private List<Transform> lobbySpawnPoints = new List<Transform>();

        private readonly Dictionary<PlayerRef, NetworkObject> _spawnedPlayers =
            new Dictionary<PlayerRef, NetworkObject>();

        private int _spawnIndex;

        public void SpawnPlayer(NetworkRunner runner, PlayerRef player)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[Spawner] Player prefab is not assigned.");
                return;
            }

            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.identity;
            if (lobbySpawnPoints.Count > 0)
            {
                Transform point = lobbySpawnPoints[_spawnIndex % lobbySpawnPoints.Count];
                _spawnIndex++;
                position = point.position;
                rotation = point.rotation;
            }

            NetworkObject obj = runner.Spawn(playerPrefab, position, rotation, player);
            _spawnedPlayers[player] = obj;

            var health = obj.GetComponent<Player.PlayerHealth>();
            health?.SetPlayerName($"Player {player.PlayerId}");
            Debug.Log($"[Spawner] Spawned player {player} at {position}");
        }

        public void DespawnPlayer(NetworkRunner runner, PlayerRef player)
        {
            if (_spawnedPlayers.TryGetValue(player, out NetworkObject obj) && obj != null)
            {
                runner.Despawn(obj);
                _spawnedPlayers.Remove(player);
            }
        }

        /// <summary>Switches a client to spectate mode after elimination.
        /// The camera follows the named target; the player's own object is
        /// left in the world as a corpse / lootable box (Stage 2).</summary>
        public void Spectate(NetworkRunner runner, PlayerRef player, NetworkObject target)
        {
            var playerObject = runner.GetPlayerObject(player);
            if (playerObject == null) return;
            var health = playerObject.GetComponent<Player.PlayerHealth>();
            if (health != null)
                health.LifeState = Player.PlayerLifeState.Spectating;
            // Camera follow is handled client-side by the HUD/camera rig
            // reading the spectate target from MatchManager.
            _ = target;
        }

        public NetworkObject GetPlayerObject(PlayerRef player)
        {
            _spawnedPlayers.TryGetValue(player, out NetworkObject obj);
            return obj;
        }
    }
}
