// Isolated: Battle Zone — Weapon controller (runtime)
// Server-authoritative shooting. The client sends fire input; the
// StateAuthority decides whether the shot is legal (fire rate, ammo,
// reload state), runs the hitscan raycast, applies damage, and bumps a
// networked shot counter. Clients render muzzle flash / tracers from the
// counter via OnChangedRender, so effects stay in sync without RPC spam.
//
// Inspector setup: attach to the player prefab next to PlayerController.
// Assign Muzzle (a child transform at the barrel tip) and WeaponView.

using System.Collections.Generic;
using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Inventory;
using IsolatedBattleZone.Player;
using UnityEngine;

namespace IsolatedBattleZone.Weapons
{
    [RequireComponent(typeof(NetworkObject))]
    public class WeaponController : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform headTransform;
        [SerializeField] private WeaponView weaponView;
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("Tuning")]
        [SerializeField] private float maxShotDistance = 500f;
        [SerializeField] private float bloomDecayPerSecond = 1.2f;

        // --- Networked state ---
        [Networked]
        public int CurrentWeaponId { get; set; }

        [Networked]
        public int AmmoInMag { get; set; }

        [Networked]
        public int ReserveAmmo { get; set; }

        [Networked]
        public bool IsReloading { get; set; }

        [Networked]
        public bool IsAiming { get; set; }

        [Networked, OnChangedRender(nameof(OnShotCounterChanged))]
        public int ShotCounter { get; set; }

        [Networked]
        public TickTimer ReloadTimer { get; set; }

        [Networked]
        public TickTimer NextShotTimer { get; set; }

        // --- Local state ---
        private WeaponData _data;
        private readonly List<AttachmentData> _attachments = new List<AttachmentData>();
        private float _bloom;
        private int _burstRemaining;
        private int _shotIndex;
        private float _recoilPitch; // visual only, applied to the local camera
        private Player.PlayerController _playerController;
        private PlayerInventory _inventory;

        // Effective stats after attachments.
        public float EffectiveDamage { get; private set; }
        public float EffectiveRecoil { get; private set; }
        public float EffectiveSpreadHip { get; private set; }
        public float EffectiveSpreadAds { get; private set; }
        public float EffectiveFireRate { get; private set; }
        public float EffectiveReloadTime { get; private set; }
        public int EffectiveMagazineSize { get; private set; }
        public WeaponData Data => _data;

        public override void Spawned()
        {
            _playerController = GetComponent<Player.PlayerController>();
            _inventory = GetComponent<PlayerInventory>();
            if (Object.HasStateAuthority && CurrentWeaponId == 0)
                EquipWeapon(WeaponDatabase.P01, startLoaded: true);
        }

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out PlayerInputData input)) return;
            if (_data == null) return;

            _bloom = Mathf.Max(0f, _bloom - bloomDecayPerSecond * Runner.DeltaTime);

            IsAiming = input.Buttons.IsSet(PlayerInputData.Aim) && CanAim();

            // Reload completion.
            if (IsReloading && ReloadTimer.Expired(Runner))
                FinishReload();

            // Reload input.
            if (input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Reload))
                TryStartReload();

            // Weapon switching (scroll / button).
            if (input.Buttons.WasPressed(PreviousButtons, PlayerInputData.SwitchWeapon) ||
                input.WeaponCycle != 0)
            {
                int dir = input.WeaponCycle != 0 ? (int)input.WeaponCycle : 1;
                CycleWeapon(dir);
            }

            // Fire input — only the StateAuthority simulates the shot.
            if (!Object.HasStateAuthority) return;
            if (!CanFire(input)) return;

            bool triggerPulled = _data.FireMode == FireMode.FullAuto
                ? input.Buttons.IsSet(PlayerInputData.Fire)
                : input.Buttons.WasPressed(PreviousButtons, PlayerInputData.Fire);

            if (_data.FireMode == FireMode.Burst)
            {
                if (triggerPulled && _burstRemaining == 0)
                    _burstRemaining = 3;
            }
            else if (triggerPulled)
            {
                FireOneShot(input);
            }

            if (_burstRemaining > 0 && NextShotTimer.ExpiredOrNotRunning(Runner))
            {
                FireOneShot(input);
                _burstRemaining--;
            }
        }

        // ---------------------------------------------------------------- firing

        private bool CanFire(PlayerInputData input)
        {
            if (IsReloading) return false;
            if (AmmoInMag <= 0)
            {
                TryStartReload();
                return false;
            }
            if (!NextShotTimer.ExpiredOrNotRunning(Runner)) return false;
            return true;
        }

        private void FireOneShot(PlayerInputData input)
        {
            // Fire-rate validation (anti-cheat): never fire faster than the weapon allows.
            float minInterval = 1f / Mathf.Max(0.01f, EffectiveFireRate);
            if (!NextShotTimer.ExpiredOrNotRunning(Runner)) return;

            AmmoInMag--;
            _shotIndex++;
            NextShotTimer = TickTimer.CreateFromSeconds(Runner,
                _data.FireMode == FireMode.BoltAction ? _data.BoltCycleTime : minInterval);

            // Spread: ADS tightens it, bloom widens it.
            float spread = (IsAiming ? EffectiveSpreadAds : EffectiveSpreadHip) + _bloom;
            _bloom += _data.RecoilBloom;

            Vector3 origin = muzzle != null ? muzzle.position : headTransform.position;
            Vector3 forward = headTransform != null ? headTransform.forward : transform.forward;

            for (int p = 0; p < _data.PelletCount; p++)
            {
                Vector2 offset = HitResolver.DeterministicSpreadOffset(
                    Runner.Tick, Object.InputAuthority.PlayerId, _shotIndex * 10 + p, spread);
                Vector3 dir = HitResolver.ApplySpread(forward, offset);
                HitInfo hit = HitResolver.ResolveRaycast(new Ray(origin, dir), maxShotDistance, hitMask);
                if (!hit.DidHit) continue;
                if (hit.Damageable == null) continue;
                if (hit.Damageable is PlayerHealth hp && hp == GetComponent<PlayerHealth>()) continue; // no self-hits

                float damage = _data.DamageAt(hit.Distance, hit.IsHeadshot) *
                    (EffectiveDamage / _data.Damage);
                var damageInfo = new DamageInfo(damage, DamageType.Bullet, hit.Point,
                    dir, hit.IsHeadshot, gameObject,
                    Object.InputAuthority.PlayerId, CurrentWeaponId, hit.Distance);
                hit.Damageable.ApplyDamage(damageInfo);

                if (Object.HasInputAuthority)
                    GameEvents.RaiseHitConfirmed(hit.IsHeadshot, !hit.Damageable.IsAlive);
            }

            // Recoil (visual, local camera only) + synced effects counter.
            _recoilPitch += EffectiveRecoil;
            ShotCounter++;
        }

        // ---------------------------------------------------------------- reload / switch

        public void TryStartReload()
        {
            if (!Object.HasStateAuthority) return;
            if (IsReloading || AmmoInMag >= EffectiveMagazineSize) return;
            if (ReserveAmmo <= 0 && _inventory != null &&
                _inventory.GetAmmo(_data.AmmoType) <= 0) return;

            IsReloading = true;
            ReloadTimer = TickTimer.CreateFromSeconds(Runner, EffectiveReloadTime);
            weaponView?.PlayReload();
        }

        private void FinishReload()
        {
            IsReloading = false;
            int need = EffectiveMagazineSize - AmmoInMag;
            int available = ReserveAmmo;
            if (_inventory != null)
                available = _inventory.GetAmmo(_data.AmmoType);
            int take = Mathf.Min(need, available);
            AmmoInMag += take;
            if (_inventory != null)
                _inventory.ConsumeAmmo(_data.AmmoType, take);
            else
                ReserveAmmo -= take;
            GameEvents.RaiseLocalWeaponChanged(CurrentWeaponId, AmmoInMag, ReserveAmmo);
        }

        public void CycleWeapon(int direction)
        {
            if (!Object.HasStateAuthority) return;
            if (_inventory == null) return;
            int next = _inventory.CycleWeaponSlot(direction);
            if (next > 0)
                EquipWeapon(next, startLoaded: false);
        }

        public void EquipWeapon(int weaponId, bool startLoaded)
        {
            if (!Object.HasStateAuthority) return;
            WeaponData data = WeaponDatabase.GetWeaponData(weaponId);
            if (data == null) return;

            _data = data;
            CurrentWeaponId = weaponId;
            _attachments.Clear();
            RecalculateStats();

            AmmoInMag = startLoaded ? EffectiveMagazineSize : 0;
            if (_inventory != null)
                ReserveAmmo = _inventory.GetAmmo(_data.AmmoType);
            IsReloading = false;
            _burstRemaining = 0;
            _bloom = 0f;
            weaponView?.ShowWeapon(_data);
            GameEvents.RaiseLocalWeaponChanged(CurrentWeaponId, AmmoInMag, ReserveAmmo);
        }

        // ---------------------------------------------------------------- attachments

        public void Attach(AttachmentData attachment)
        {
            if (attachment == null || _data == null) return;
            if (!System.Array.Exists(_data.SupportedAttachments, s => s == attachment.Slot)) return;
            _attachments.RemoveAll(a => a.Slot == attachment.Slot);
            _attachments.Add(attachment);
            RecalculateStats();
        }

        public void Detach(AttachmentSlot slot)
        {
            _attachments.RemoveAll(a => a.Slot == slot);
            RecalculateStats();
        }

        private void RecalculateStats()
        {
            if (_data == null) return;
            float dmg = 1f, rec = 1f, spr = 1f, rate = 1f, reload = 1f;
            int magBonus = 0;
            foreach (var a in _attachments)
            {
                dmg *= a.DamageMultiplier;
                rec *= a.RecoilMultiplier;
                spr *= a.SpreadMultiplier;
                rate *= a.FireRateMultiplier;
                reload *= a.ReloadTimeMultiplier;
                magBonus += a.MagazineBonus;
            }
            EffectiveDamage = _data.Damage * dmg;
            EffectiveRecoil = _data.Recoil * rec;
            EffectiveSpreadHip = _data.HipSpread * spr;
            EffectiveSpreadAds = _data.AdsSpread * spr;
            EffectiveFireRate = _data.FireRate * rate;
            EffectiveReloadTime = _data.ReloadTime * reload;
            EffectiveMagazineSize = _data.MagazineSize + magBonus;
        }

        // ---------------------------------------------------------------- queries

        public bool CanAim()
        {
            return _data != null && !IsReloading &&
                   _playerController != null &&
                   _playerController.State != MovementState.Sprinting &&
                   _playerController.State != MovementState.Sliding &&
                   _playerController.State != MovementState.Parachuting;
        }

        /// <summary>Recoil pitch for the local camera to apply this frame.</summary>
        public float ConsumeRecoilPitch()
        {
            float r = _recoilPitch;
            _recoilPitch = 0f;
            return r;
        }

        private void OnShotCounterChanged()
        {
            weaponView?.PlayMuzzleFlash();
            if (Object.HasInputAuthority)
                GameEvents.RaiseLocalWeaponChanged(CurrentWeaponId, AmmoInMag, ReserveAmmo);
        }

        // Fusion keeps the previous tick's buttons locally for WasPressed().
        private NetworkButtons _previousButtons;
        private NetworkButtons PreviousButtons => _previousButtons;

        public override void Render()
        {
            if (GetInput(out PlayerInputData input))
                _previousButtons = input.Buttons;
        }
    }
}
