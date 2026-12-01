// Isolated: Battle Zone — Mythic weapon data (ScriptableObject)
// Original cosmetic progression system. Each mythic weapon is an original
// design (Glorious Blaze, Grimending, Void Reaper, Frost Dominion,
// Celestial Ruin, Inferno Crown) with 6 upgrade levels:
//   1 Base appearance | 2 Animated texture | 3 Improved muzzle effect
//   4 Special reload animation | 5 Unique elimination effect
//   6 Final evolved appearance
// Inspector setup: Right-click > Create > Isolated > Mythic Weapon Data.
// Assign the base WeaponData, the 6 level entries and (optionally) the
// effect prefabs. The WeaponView calls PlayMuzzleEffect / PlayReloadEffect
// / PlayInspectEffect / PlayEliminationEffect at the right moments.

using UnityEngine;

namespace IsolatedBattleZone.Cosmetics
{
    [System.Serializable]
    public struct MythicUpgradeLevel
    {
        public int Level; // 1..6
        public string Title;
        public string Description;

        [Tooltip("Animated material applied to the weapon at this level (level 2+).")]
        public Material AnimatedMaterial;

        [Tooltip("Muzzle effect prefab (level 3+).")]
        public GameObject MuzzleEffectPrefab;

        [Tooltip("Elimination effect prefab (level 5+).")]
        public GameObject EliminationEffectPrefab;

        [Tooltip("Kill-feed icon for this level (level 5+).")]
        public Sprite KillfeedIcon;
    }

    [CreateAssetMenu(menuName = "Isolated/Mythic Weapon Data", fileName = "MythicWeaponData")]
    public class MythicWeaponData : ScriptableObject
    {
        [Header("Identity — all original designs")]
        public string MythicId = "mythic_glorious_blaze";
        public string DisplayName = "Glorious Blaze";
        public string Lore = "Forged from the last ember of the old foundry.";

        [Header("Base weapon this mythic is built on")]
        public Weapons.WeaponData BaseWeapon;

        [Header("Upgrade levels (exactly 6)")]
        public MythicUpgradeLevel[] Levels = new MythicUpgradeLevel[6];

        [Header("Current level (player progression)")]
        [Range(1, 6)]
        public int CurrentLevel = 1;

        public MythicUpgradeLevel CurrentLevelData
        {
            get
            {
                if (Levels == null || Levels.Length == 0) return default;
                int index = Mathf.Clamp(CurrentLevel - 1, 0, Levels.Length - 1);
                return Levels[index];
            }
        }

        public bool IsMaxLevel => CurrentLevel >= 6;

        public void PlayMuzzleEffect(Transform muzzleTip)
        {
            if (CurrentLevel < 3 || muzzleTip == null) return;
            var level = CurrentLevelData;
            if (level.MuzzleEffectPrefab != null)
            {
                var fx = Instantiate(level.MuzzleEffectPrefab, muzzleTip.position, muzzleTip.rotation);
                Destroy(fx, 1.5f);
            }
        }

        public void PlayReloadEffect()
        {
            // Level 4: the special reload animation is driven by the weapon
            // Animator (trigger "MythicReload") — the Animator Controller
            // asset is an Editor step. This hook exists so the view can call it.
        }

        public void PlayInspectEffect()
        {
            // Inspect animation hook (Animator trigger "MythicInspect").
        }

        public void PlayEliminationEffect(Vector3 position)
        {
            if (CurrentLevel < 5) return;
            var level = CurrentLevelData;
            if (level.EliminationEffectPrefab != null)
            {
                var fx = Instantiate(level.EliminationEffectPrefab, position, Quaternion.identity);
                Destroy(fx, 3f);
            }
        }
    }
}
