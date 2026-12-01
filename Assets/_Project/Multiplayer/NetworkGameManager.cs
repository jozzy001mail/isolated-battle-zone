// Isolated: Battle Zone — Network game manager
// Owns the Photon Fusion NetworkRunner lifecycle: create, start game,
// shutdown, and the runner callbacks (player joined / left).
// Inspector setup: a GameObject in the bootstrap scene (index 0) with this
// script + a FusionConfig asset assigned. Call StartMatchmaking() from the
// main-menu Play button. The runner is created at runtime — no runner
// prefab is needed in the scene.

using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace IsolatedBattleZone.Multiplayer
{
    public class NetworkGameManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        [Header("Config")]
        [SerializeField] private FusionConfig config;

        [Header("Prefabs")]
        [SerializeField] private PlayerSpawner playerSpawner;

        public NetworkRunner Runner { get; private set; }
        public bool IsRunning => Runner != null;

        private readonly List<PlayerRef> _connectedPlayers = new List<PlayerRef>();

        public IReadOnlyList<PlayerRef> ConnectedPlayers => _connectedPlayers;

        // ---------------------------------------------------------------- start

        /// <summary>Called from the main menu Play button.</summary>
        public void StartMatchmaking()
        {
            if (Runner != null)
            {
                Debug.LogWarning("[Network] Runner already exists.");
                return;
            }
            if (config == null || !config.IsConfigured)
            {
                Debug.LogError("[Network] FusionConfig is missing or the Photon AppId is still " +
                    "the placeholder. Create a Photon Fusion app at dashboard.photonengine.com " +
                    "and paste the AppId into the FusionConfig asset.");
                return;
            }
            StartGameAsync();
        }

        private async void StartGameAsync()
        {
            var runnerObject = new GameObject("NetworkRunner");
            DontDestroyOnLoad(runnerObject);
            Runner = runnerObject.AddComponent<NetworkRunner>();
            Runner.AddCallbacks(this);
            Runner.ProvideInput = true;

            var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();

            var args = new StartGameArgs
            {
                GameMode = config.GameMode,
                SessionName = config.SessionName,
                PlayerCount = config.MaxPlayers,
                Scene = SceneRef.FromIndex(config.MapSceneIndex),
                SceneManager = sceneManager,
                CustomPhotonAppSettings = new Fusion.Photon.Realtime.AppSettings
                {
                    AppIdFusion = config.PhotonAppId
                }
            };

            var result = await Runner.StartGame(args);
            if (!result.Ok)
            {
                Debug.LogError($"[Network] StartGame failed: {result.ShutdownReason}");
                Destroy(runnerObject);
                Runner = null;
                return;
            }

            Debug.Log($"[Network] Runner started. Mode={config.GameMode}, Session={config.SessionName}");
        }

        public void Shutdown()
        {
            if (Runner != null)
            {
                Runner.Shutdown();
                Runner = null;
            }
            _connectedPlayers.Clear();
        }

        private void OnDestroy() => Shutdown();

        // ---------------------------------------------------------------- callbacks

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[Network] Player joined: {player}");
            _connectedPlayers.Add(player);
            if (runner.IsServer)
                playerSpawner?.SpawnPlayer(runner, player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[Network] Player left: {player}");
            _connectedPlayers.Remove(player);
            if (runner.IsServer)
                playerSpawner?.DespawnPlayer(runner, player);
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            // Pull the local input provider's data each tick. The provider is
            // set by the UI layer (touch controls on mobile, keyboard in Editor).
            var provider = UI.MobileInputProvider.Instance;
            if (provider == null) return;
            input.Set(provider.CollectInput());
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            Debug.Log($"[Network] Shutdown: {reason}");
            Runner = null;
        }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ArraySegment<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}
