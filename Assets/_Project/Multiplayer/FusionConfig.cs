// Isolated: Battle Zone — Fusion config (ScriptableObject)
// Holds the Photon Fusion connection settings. The AppId is a PLACEHOLDER
// on purpose: no Photon account has been created for this project, and the
// owner supplies their own AppId from the Photon dashboard.
// Inspector setup: Right-click > Create > Isolated > Fusion Config, then
// paste the AppId from https://dashboard.photonengine.com (Fusion product).

using Fusion;
using UnityEngine;

namespace IsolatedBattleZone.Multiplayer
{
    [CreateAssetMenu(menuName = "Isolated/Fusion Config", fileName = "FusionConfig")]
    public class FusionConfig : ScriptableObject
    {
        [Header("Photon Fusion")]
        [Tooltip("PASTE YOUR OWN Photon Fusion AppId here. No account has been created for this project; the owner creates one at dashboard.photonengine.com and pastes the AppId. The game will not connect while this is the placeholder.")]
        public string PhotonAppId = "YOUR_PHOTON_APP_ID_HERE";

        [Tooltip("Shared = Photon-hosted relay (fastest to test). Server = dedicated server build (production).")]
        public GameMode GameMode = GameMode.Shared;

        public string SessionName = "isolated-battle-zone";

        [Tooltip("Battle Royale target: 100 players.")]
        public int MaxPlayers = 100;

        [Tooltip("Build-settings index of the Battle Royale map scene.")]
        public int MapSceneIndex = 1;

        [Header("Timeouts")]
        public int ConnectionTimeoutSeconds = 10;

        public bool IsConfigured => !string.IsNullOrEmpty(PhotonAppId) &&
                                    PhotonAppId != "YOUR_PHOTON_APP_ID_HERE";
    }
}
