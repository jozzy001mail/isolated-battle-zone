// Isolated: Battle Zone — Weapon view (presentation)
// Client-side visuals for the equipped weapon: muzzle flash, tracer,
// reload / inspect animation hooks. No gameplay logic lives here — the
// WeaponController decides what happened; this only shows it.
// Inspector setup: child of the player prefab, under the camera rig.
// Assign MuzzleFlash (light + particle system), TracerPrefab (line) and
// the Animator. Mythic weapons hook their effects here via ShowWeapon().

using UnityEngine;

namespace IsolatedBattleZone.Weapons
{
    public class WeaponView : MonoBehaviour
    {
        [Header("Muzzle")]
        [SerializeField] private Light muzzleFlashLight;
        [SerializeField] private ParticleSystem muzzleFlashParticles;
        [SerializeField] private Transform muzzleTip;

        [Header("Tracer / impact")]
        [SerializeField] private GameObject tracerPrefab;
        [SerializeField] private GameObject impactPrefab;

        [Header("Animation")]
        [SerializeField] private Animator weaponAnimator;

        private float _flashTimer;
        private WeaponData _currentWeapon;
        private Cosmetics.MythicWeaponData _mythic;

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && muzzleFlashLight != null)
                    muzzleFlashLight.enabled = false;
            }
        }

        /// <summary>Called by WeaponController when the equipped weapon changes.</summary>
        public void ShowWeapon(WeaponData data)
        {
            _currentWeapon = data;
            _mythic = null;
            if (weaponAnimator != null)
                weaponAnimator.SetInteger("WeaponId", data.WeaponId);
        }

        /// <summary>Called by WeaponController when a mythic variant is equipped.</summary>
        public void ShowMythicWeapon(Cosmetics.MythicWeaponData mythic)
        {
            _mythic = mythic;
            if (mythic != null)
                ShowWeapon(mythic.BaseWeapon);
        }

        /// <summary>Called from OnChangedRender when the server fires a shot.</summary>
        public void PlayMuzzleFlash()
        {
            if (_currentWeapon == null) return;
            _flashTimer = _currentWeapon.MuzzleFlashDuration;
            if (muzzleFlashLight != null)
            {
                muzzleFlashLight.enabled = true;
                muzzleFlashLight.intensity = _mythic != null ? 3.5f : 2f;
            }
            muzzleFlashParticles?.Play();
            _mythic?.PlayMuzzleEffect(muzzleTip);
        }

        public void PlayReload()
        {
            if (weaponAnimator != null)
                weaponAnimator.SetTrigger("Reload");
            _mythic?.PlayReloadEffect();
        }

        public void PlayInspect()
        {
            if (weaponAnimator != null)
                weaponAnimator.SetTrigger("Inspect");
            _mythic?.PlayInspectEffect();
        }

        /// <summary>Draws a tracer from the muzzle to the hit point.</summary>
        public void SpawnTracer(Vector3 hitPoint)
        {
            if (tracerPrefab == null || muzzleTip == null) return;
            GameObject tracer = Instantiate(tracerPrefab, muzzleTip.position, Quaternion.identity);
            var line = tracer.GetComponent<LineRenderer>();
            if (line != null)
            {
                line.SetPosition(0, muzzleTip.position);
                line.SetPosition(1, hitPoint);
            }
            Destroy(tracer, 0.08f);
        }

        /// <summary>Spawns a bullet-impact effect (sparks / dust / blood handled by the target).</summary>
        public void SpawnImpact(Vector3 point, Vector3 normal)
        {
            if (impactPrefab == null) return;
            Instantiate(impactPrefab, point, Quaternion.LookRotation(normal));
        }
    }
}
