// Isolated: Battle Zone — Weapon data (ScriptableObject)
// One WeaponData asset per weapon. In the Editor, create them with
// Right-click > Create > Isolated > Weapon Data, or use the
// Isolated/Setup/Create Weapon Data Assets menu (Editor/ProjectSetup.cs),
// which generates all 16 from WeaponDatabase.
// Runtime code reads these values only — never hard-codes weapon stats.

using UnityEngine;

namespace IsolatedBattleZone.Weapons
{
    public enum WeaponCategory
    {
        AssaultRifle,
        Shotgun,
        LMG,
        Sniper,
        SMG,
        Pistol
    }

    public enum FireMode
    {
        SemiAuto,   // one shot per trigger pull
        FullAuto,   // hold to fire
        Burst,      // 3-round burst per pull
        BoltAction  // semi-auto with a bolt-cycle delay after each shot
    }

    public enum AmmoType
    {
        Light,
        Medium,
        Heavy,
        Shells,
        Sniper,
        Energy
    }

    [CreateAssetMenu(menuName = "Isolated/Weapon Data", fileName = "WeaponData")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public int WeaponId;
        public string DisplayName = "AR-01";
        public WeaponCategory Category = WeaponCategory.AssaultRifle;
        public FireMode FireMode = FireMode.FullAuto;

        [Header("Damage")]
        public float Damage = 25f;
        public float HeadshotMultiplier = 1.5f;
        [Tooltip("Damage stays full until this distance (m), then falls off linearly.")]
        public float DamageFalloffStart = 30f;
        [Tooltip("Damage at/beyond this distance (m) is Damage * FalloffMinMultiplier.")]
        public float DamageFalloffEnd = 120f;
        public float FalloffMinMultiplier = 0.5f;
        public int PelletCount = 1; // shotguns fire several pellets per shot

        [Header("Fire rate & handling")]
        [Tooltip("Rounds per second.")]
        public float FireRate = 10f;
        [Tooltip("Bolt-action cycle time after each shot (s).")]
        public float BoltCycleTime = 1.1f;
        [Tooltip("Recoil kick per shot (degrees of pitch added).")]
        public float Recoil = 0.6f;
        [Tooltip("Bloom added to spread per shot; decays over time.")]
        public float RecoilBloom = 0.15f;
        [Tooltip("Hip-fire spread (degrees).")]
        public float HipSpread = 2.5f;
        [Tooltip("ADS spread (degrees).")]
        public float AdsSpread = 0.4f;
        [Tooltip("Seconds to fully aim down sights.")]
        public float AdsTime = 0.25f;
        public float AdsFov = 55f;
        public float AdsMoveSpeedMultiplier = 0.55f;

        [Header("Magazine & reload")]
        public int MagazineSize = 30;
        public float ReloadTime = 2.2f;
        public float SwitchTime = 0.5f;

        [Header("Range")]
        public float EffectiveRange = 150f;

        [Header("Ammo")]
        public AmmoType AmmoType = AmmoType.Medium;

        [Header("Attachments")]
        public AttachmentSlot[] SupportedAttachments =
        {
            AttachmentSlot.Muzzle, AttachmentSlot.Optic,
            AttachmentSlot.Underbarrel, AttachmentSlot.Magazine
        };

        [Header("Presentation (Editor-assigned)")]
        [Tooltip("Weapon model prefab with a WeaponView component.")]
        public GameObject WeaponPrefab;
        public AudioClip FireSound;
        public AudioClip ReloadSound;
        public float MuzzleFlashDuration = 0.05f;

        /// <summary>Damage after distance falloff and headshot multiplier.</summary>
        public float DamageAt(float distance, bool headshot)
        {
            float d = Damage;
            if (distance > DamageFalloffStart)
            {
                float t = Mathf.Clamp01((distance - DamageFalloffStart) /
                    Mathf.Max(0.01f, DamageFalloffEnd - DamageFalloffStart));
                d = Damage * Mathf.Lerp(1f, FalloffMinMultiplier, t);
            }
            if (headshot) d *= HeadshotMultiplier;
            return d;
        }

        public float SecondsPerShot => 1f / Mathf.Max(0.01f, FireRate);
    }
}
