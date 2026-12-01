// Isolated: Battle Zone — Editor project setup
// Menu helpers that generate the data assets Stage 1 defines in code.
// Unity Editor only (this file lives in an Editor folder).
//   Isolated/Setup/Create Weapon Data Assets  — generates all 16 WeaponData
//     assets from WeaponDatabase into Assets/_Project/Weapons/Data/Generated/
//   Isolated/Setup/Create Config Assets       — generates FusionConfig and
//     MatchConfig assets with Stage 1 defaults.
// After running these, assign the generated assets to the prefabs as the
// README describes. Re-running is safe: existing assets are left untouched.

#if UNITY_EDITOR
using System.IO;
using IsolatedBattleZone.Match;
using IsolatedBattleZone.Multiplayer;
using IsolatedBattleZone.Weapons;
using UnityEditor;
using UnityEngine;

namespace IsolatedBattleZone.Editor
{
    public static class ProjectSetup
    {
        private const string WeaponOutputDir = "Assets/_Project/Weapons/Data/Generated";
        private const string ConfigOutputDir = "Assets/_Project/Multiplayer";

        [MenuItem("Isolated/Setup/Create Weapon Data Assets")]
        public static void CreateWeaponDataAssets()
        {
            Directory.CreateDirectory(WeaponOutputDir);
            int created = 0, skipped = 0;

            foreach (int weaponId in WeaponDatabase.AllWeaponIds)
            {
                string displayName = WeaponDatabase.DisplayName(weaponId);
                string path = $"{WeaponOutputDir}/{displayName}.asset";
                if (File.Exists(path))
                {
                    skipped++;
                    continue;
                }

                WeaponData data = WeaponDatabase.GetWeaponData(weaponId);
                if (data == null)
                {
                    Debug.LogWarning($"[Setup] No database row for weapon id {weaponId}.");
                    continue;
                }

                // Clone the runtime instance so the cached database entry is
                // not itself turned into the asset.
                WeaponData asset = Object.Instantiate(data);
                asset.name = displayName;
                AssetDatabase.CreateAsset(asset, path);
                created++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Setup] Weapon data assets: {created} created, {skipped} already existed in {WeaponOutputDir}.");
        }

        [MenuItem("Isolated/Setup/Create Config Assets")]
        public static void CreateConfigAssets()
        {
            Directory.CreateDirectory(ConfigOutputDir);

            string fusionPath = $"{ConfigOutputDir}/FusionConfig.asset";
            if (!File.Exists(fusionPath))
            {
                var fusion = ScriptableObject.CreateInstance<FusionConfig>();
                AssetDatabase.CreateAsset(fusion, fusionPath);
                Debug.Log("[Setup] Created FusionConfig asset. Paste your Photon AppId into it (see README).");
            }

            string matchPath = "Assets/_Project/Match/MatchConfig.asset";
            if (!File.Exists(matchPath))
            {
                var match = ScriptableObject.CreateInstance<MatchConfig>();
                AssetDatabase.CreateAsset(match, matchPath);
                Debug.Log("[Setup] Created MatchConfig asset.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
#endif
