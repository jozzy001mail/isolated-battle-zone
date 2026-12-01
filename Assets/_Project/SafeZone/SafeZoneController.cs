// Isolated: Battle Zone — Shrinking safe zone
// Server-authoritative circle. The first circle is random inside the map;
// each phase picks a new random centre inside the current circle and a
// smaller radius. Centre/radius are networked, so the HUD and minimap
// render the same circle on every client. Out-of-zone damage is applied
// on the server every tick (zone damage bypasses armor).
// Inspector setup: a GameObject in the map scene with this script.
// Set MapCentre / MapRadius to the island bounds; tune Phases in the
// Inspector (or leave the defaults, which are the shipped balance).

using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Player;
using UnityEngine;

namespace IsolatedBattleZone.SafeZone
{
    [RequireComponent(typeof(NetworkObject))]
    public class SafeZoneController : NetworkBehaviour
    {
        [Header("Map bounds")]
        [SerializeField] private Vector3 mapCentre = Vector3.zero;
        [SerializeField] private float mapRadius = 900f;

        [Header("First circle")]
        [SerializeField] private float firstCircleRadius = 650f;

        [Header("Phases (warning / shrink / wait / factor / dps)")]
        [SerializeField] private SafeZonePhase[] phases =
        {
            new SafeZonePhase(30f, 45f, 30f, 0.62f, 1f),
            new SafeZonePhase(25f, 40f, 25f, 0.60f, 2f),
            new SafeZonePhase(20f, 35f, 20f, 0.58f, 4f),
            new SafeZonePhase(15f, 30f, 15f, 0.55f, 6f),
            new SafeZonePhase(12f, 25f, 12f, 0.50f, 8f),
            new SafeZonePhase(10f, 20f, 10f, 0.45f, 10f),
            new SafeZonePhase(8f,  15f, 0f,  0.30f, 12f),
            new SafeZonePhase(5f,  10f, 0f,  0.20f, 15f),
        };

        // --- Networked state (what the HUD / minimap renders) ---
        [Networked, OnChangedRender(nameof(OnZoneChangedRender))]
        public Vector3 CurrentCenter { get; set; }

        [Networked, OnChangedRender(nameof(OnZoneChangedRender))]
        public float CurrentRadius { get; set; }

        [Networked]
        public Vector3 TargetCenter { get; set; }

        [Networked]
        public float TargetRadius { get; set; }

        [Networked]
        public int PhaseIndex { get; set; }

        [Networked]
        public TickTimer PhaseTimer { get; set; }

        // Local phase sub-state (server only).
        private enum SubPhase { Warning, Shrinking, Waiting, Done }
        private SubPhase _subPhase = SubPhase.Done;
        private float _damageAccumulator;
        private Vector3 _shrinkFromCenter;
        private float _shrinkFromRadius;

        public bool IsFinalPhase => PhaseIndex >= phases.Length - 1;
        public bool IsRunning => _subPhase != SubPhase.Done;

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
            {
                CurrentCenter = mapCentre;
                CurrentRadius = mapRadius;
                TargetCenter = mapCentre;
                TargetRadius = mapRadius;
            }
        }

        /// <summary>Called by MatchManager when the Combat phase starts.</summary>
        public void StartZone()
        {
            if (!Object.HasStateAuthority) return;
            // Random first circle inside the map.
            Vector2 offset = Random.insideUnitCircle * (mapRadius - firstCircleRadius);
            CurrentCenter = mapCentre + new Vector3(offset.x, 0f, offset.y);
            CurrentRadius = firstCircleRadius;
            PhaseIndex = 0;
            BeginWarning();
            GameEvents.RaiseSafeZoneChanged(CurrentCenter, CurrentRadius);
        }

        public void ResetZone()
        {
            if (!Object.HasStateAuthority) return;
            CurrentCenter = mapCentre;
            CurrentRadius = mapRadius;
            TargetCenter = mapCentre;
            TargetRadius = mapRadius;
            PhaseIndex = 0;
            _subPhase = SubPhase.Done;
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || _subPhase == SubPhase.Done) return;
            if (PhaseIndex >= phases.Length)
            {
                _subPhase = SubPhase.Done;
                return;
            }

            SafeZonePhase phase = phases[PhaseIndex];

            switch (_subPhase)
            {
                case SubPhase.Warning:
                    if (PhaseTimer.Expired(Runner))
                    {
                        // Capture the shrink-start values for a linear interpolation.
                        _shrinkFromCenter = CurrentCenter;
                        _shrinkFromRadius = CurrentRadius;
                        _subPhase = SubPhase.Shrinking;
                        PhaseTimer = TickTimer.CreateFromSeconds(Runner, phase.ShrinkTime);
                    }
                    break;

                case SubPhase.Shrinking:
                {
                    float total = Mathf.Max(0.01f, phase.ShrinkTime);
                    float remaining = PhaseTimer.RemainingTime(Runner).GetValueOrDefault(0f);
                    float t = 1f - Mathf.Clamp01(remaining / total);
                    // Linear interpolation from the stored shrink-start values.
                    CurrentCenter = Vector3.Lerp(_shrinkFromCenter, TargetCenter, t);
                    CurrentRadius = Mathf.Lerp(_shrinkFromRadius, TargetRadius, t);
                    if (PhaseTimer.Expired(Runner))
                    {
                        CurrentCenter = TargetCenter;
                        CurrentRadius = TargetRadius;
                        _subPhase = SubPhase.Waiting;
                        PhaseTimer = TickTimer.CreateFromSeconds(Runner, phase.WaitTime);
                    }
                    break;
                }

                case SubPhase.Waiting:
                    if (PhaseTimer.Expired(Runner))
                    {
                        PhaseIndex++;
                        if (PhaseIndex >= phases.Length)
                            _subPhase = SubPhase.Done;
                        else
                            BeginWarning();
                    }
                    break;
            }

            ApplyZoneDamage(phase.DamagePerSecond);
        }

        private void BeginWarning()
        {
            SafeZonePhase phase = phases[PhaseIndex];
            // New centre: random point inside the current circle, keeping the
            // new (smaller) circle fully inside the old one.
            float newRadius = CurrentRadius * phase.ShrinkFactor;
            float maxOffset = Mathf.Max(0f, CurrentRadius - newRadius);
            Vector2 offset = Random.insideUnitCircle * maxOffset;
            TargetCenter = CurrentCenter + new Vector3(offset.x, 0f, offset.y);
            TargetRadius = newRadius;

            _subPhase = SubPhase.Warning;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, phase.WarningTime);
            GameEvents.RaiseSafeZoneWarning(phase.WarningTime);
            GameEvents.RaiseSafeZoneChanged(CurrentCenter, CurrentRadius);
        }

        private void ApplyZoneDamage(float dps)
        {
            if (dps <= 0f) return;
            _damageAccumulator += dps * Runner.DeltaTime;
            if (_damageAccumulator < 1f) return;
            float damage = Mathf.Floor(_damageAccumulator);
            _damageAccumulator -= damage;

            bool localOutside = false;
            foreach (var player in Runner.ActivePlayers)
            {
                var obj = Runner.GetPlayerObject(player);
                var health = obj?.GetComponent<PlayerHealth>();
                if (health == null || !health.IsAlive) continue;

                Vector3 pos = obj.transform.position;
                float dist = Vector2.Distance(new Vector2(pos.x, pos.z),
                    new Vector2(CurrentCenter.x, CurrentCenter.z));
                if (dist <= CurrentRadius) continue;

                health.ApplyDamage(new DamageInfo(damage, DamageType.Zone, pos,
                    Vector3.down, false, null, 0, 0, 0f));
                if (obj.HasInputAuthority) localOutside = true;
            }
            GameEvents.RaiseLocalPlayerOutsideZone(localOutside);
        }

        private void OnZoneChangedRender()
        {
            GameEvents.RaiseSafeZoneChanged(CurrentCenter, CurrentRadius);
        }
    }
}
