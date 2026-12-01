// Isolated: Battle Zone — Loot spawner
// Spawns loot containers at map spawn points when a match starts, and
// drops supply drops at random locations during the match.
// Runs on the server only. Inspector setup: empty GameObject in the map
// scene, assign ContainerPrefab, GroundTable, SupplyDropTable and the
// SpawnPoints (empty transforms placed by level design).

using System.Collections.Generic;
using Fusion;
using IsolatedBattleZone.Core;
using UnityEngine;

namespace IsolatedBattleZone.Loot
{
    public class LootSpawner : MonoBehaviour
    {
        [Header("Prefabs & tables")]
        [SerializeField] private LootContainer containerPrefab;
        [SerializeField] private LootContainer supplyDropPrefab;
        [SerializeField] private LootTable groundTable;
        [SerializeField] private LootTable supplyDropTable;

        [Header("Spawn points")]
        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

        [Header("Supply drops")]
        [SerializeField] private int supplyDropsPerMatch = 4;
        [SerializeField] private float firstDropDelay = 120f;
        [SerializeField] private float dropInterval = 90f;
        [SerializeField] private float mapRadius = 900f;

        private NetworkRunner _runner;
        private int _dropsSpawned;
        private float _nextDropTime;

        public void Initialise(NetworkRunner runner)
        {
            _runner = runner;
        }

        /// <summary>Called by MatchManager when the match enters the Combat phase.</summary>
        public void SpawnInitialLoot()
        {
            if (_runner == null || !_runner.IsServer) return;
            foreach (var point in spawnPoints)
            {
                if (point == null) continue;
                var container = _runner.Spawn(containerPrefab, point.position, point.rotation);
                // The container's own Spawned() rolls its loot from its table.
                _ = container;
            }
            _dropsSpawned = 0;
            _nextDropTime = Time.time + firstDropDelay;
        }

        private void Update()
        {
            if (_runner == null || !_runner.IsServer) return;
            if (_dropsSpawned >= supplyDropsPerMatch) return;
            if (Time.time < _nextDropTime) return;

            SpawnSupplyDrop();
            _dropsSpawned++;
            _nextDropTime = Time.time + dropInterval;
        }

        private void SpawnSupplyDrop()
        {
            // Random point inside the map, biased toward the current safe zone
            // when one exists (supply drops should stay reachable).
            Vector3 zoneCentre = Vector3.zero;
            float zoneRadius = mapRadius;
            var zone = FindFirstObjectByType<SafeZone.SafeZoneController>();
            if (zone != null)
            {
                zoneCentre = zone.CurrentCenter;
                zoneRadius = zone.CurrentRadius;
            }

            Vector2 offset = Random.insideUnitCircle * zoneRadius * 0.8f;
            Vector3 pos = new Vector3(zoneCentre.x + offset.x, 0f, zoneCentre.z + offset.y);
            // Drop from the sky: spawn high and let the container's fall logic
            // (or a simple parachute visual) bring it down. Ground height is
            // resolved by a raycast to the terrain.
            if (Physics.Raycast(new Vector3(pos.x, 500f, pos.z), Vector3.down,
                    out RaycastHit hit, 600f, LayerMask.GetMask("Default")))
                pos.y = hit.point.y;

            var drop = _runner.Spawn(supplyDropPrefab, pos + Vector3.up * 60f, Quaternion.identity);
            _ = drop;
            GameEvents.RaiseSafeZoneWarning(0f); // UI hook: a supply drop is inbound
        }
    }
}
