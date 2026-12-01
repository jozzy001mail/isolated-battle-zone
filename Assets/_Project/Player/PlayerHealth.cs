// Isolated: Battle Zone — Player health, armor, downed & revive
// Server-authoritative health. All damage flows through ApplyDamage on the
// StateAuthority; clients only render the result via OnChangedRender.
// Armor absorbs damage first (flat pool). Zone damage bypasses armor.
// Downed state: in squad matches a lethal hit downs the player instead of
// eliminating them; a squadmate can revive within the bleed-out window.

using Fusion;
using IsolatedBattleZone.Core;
using UnityEngine;

namespace IsolatedBattleZone.Player
{
    [RequireComponent(typeof(NetworkObject))]
    public class PlayerHealth : NetworkBehaviour, IHealth, IReviveable
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float maxArmor = 100f;

        [Header("Downed")]
        [SerializeField] private float bleedOutSeconds = 30f;
        [SerializeField] private float reviveSeconds = 5f;
        [SerializeField] private float reviveHealth = 50f;

        [Networked, OnChangedRender(nameof(OnHealthChangedRender))]
        public float Health { get; set; }

        [Networked, OnChangedRender(nameof(OnHealthChangedRender))]
        public float Armor { get; set; }

        [Networked]
        public PlayerLifeState LifeState { get; set; }

        [Networked]
        public TickTimer BleedOutTimer { get; set; }

        [Networked]
        public float ReviveProgress { get; set; }

        public float MaxHealth => maxHealth;
        public float MaxArmor => maxArmor;
        public bool IsAlive => LifeState == PlayerLifeState.Alive || LifeState == PlayerLifeState.Downed;
        public bool IsDowned => LifeState == PlayerLifeState.Downed;

        private PlayerController _controller;
        private string _playerName = "Player";

        public override void Spawned()
        {
            _controller = GetComponent<PlayerController>();
            if (Object.HasStateAuthority)
            {
                Health = maxHealth;
                Armor = 0f;
                LifeState = PlayerLifeState.Alive;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority) return;

            if (LifeState == PlayerLifeState.Downed)
            {
                // Bleed-out counts down; when it expires the player is eliminated.
                if (BleedOutTimer.Expired(Runner))
                    Eliminate(null, -1, false);
            }
        }

        // ---------------------------------------------------------------- damage

        public void ApplyDamage(DamageInfo damage)
        {
            if (!Object.HasStateAuthority) return;
            if (LifeState == PlayerLifeState.Eliminated || LifeState == PlayerLifeState.Spectating) return;

            float remaining = damage.Amount;

            // Zone damage bypasses armor; everything else is absorbed by armor first.
            if (damage.Type != DamageType.Zone && Armor > 0f)
            {
                float absorbed = Mathf.Min(Armor, remaining);
                Armor -= absorbed;
                remaining -= absorbed;
            }

            Health -= remaining;

            if (Health <= 0f)
            {
                Health = 0f;
                OnLethalDamage(damage);
            }
        }

        private void OnLethalDamage(DamageInfo damage)
        {
            // Squad play: a lethal hit downs the player instead of eliminating them.
            // Solo (no squad) or a second lethal hit while downed eliminates.
            bool squadMode = _controller != null && _controller.SquadId != 0;

            if (squadMode && LifeState == PlayerLifeState.Alive)
            {
                LifeState = PlayerLifeState.Downed;
                BleedOutTimer = TickTimer.CreateFromSeconds(Runner, bleedOutSeconds);
                ReviveProgress = 0f;
                _controller?.SetMovementState(MovementState.Downed);
                GameEvents.RaisePlayerEliminated(_playerName,
                    damage.Attacker != null ? damage.Attacker.name : "Zone",
                    damage.WeaponId, damage.IsHeadshot, downed: true);
                GameEvents.RaiseLocalDownedChanged(Object.HasInputAuthority);
            }
            else
            {
                Eliminate(damage.Attacker, damage.WeaponId, damage.IsHeadshot);
            }
        }

        private void Eliminate(GameObject killer, int weaponId, bool headshot)
        {
            LifeState = PlayerLifeState.Eliminated;
            _controller?.SetMovementState(MovementState.Dead);
            _controller?.OnEliminated();
            GameEvents.RaisePlayerEliminated(_playerName,
                killer != null ? killer.name : "Zone",
                weaponId, headshot, downed: false);
            if (Object.HasInputAuthority)
                GameEvents.RaiseLocalDownedChanged(false);
        }

        public void Heal(float amount)
        {
            if (!Object.HasStateAuthority) return;
            if (LifeState != PlayerLifeState.Alive) return;
            Health = Mathf.Min(maxHealth, Health + amount);
        }

        public void AddArmor(float amount)
        {
            if (!Object.HasStateAuthority) return;
            if (LifeState != PlayerLifeState.Alive) return;
            Armor = Mathf.Min(maxArmor, Armor + amount);
        }

        // ---------------------------------------------------------------- revive

        public void StartRevive(GameObject reviver)
        {
            if (!Object.HasStateAuthority) return;
            if (LifeState != PlayerLifeState.Downed) return;
            // Progress is advanced by PlayerInteraction while the reviver holds the button.
            ReviveProgress = Mathf.Clamp01(ReviveProgress + Runner.DeltaTime / reviveSeconds);
            if (ReviveProgress >= 1f)
                CompleteRevive();
        }

        public void CancelRevive()
        {
            if (!Object.HasStateAuthority) return;
            ReviveProgress = 0f;
        }

        public void CompleteRevive()
        {
            if (!Object.HasStateAuthority) return;
            LifeState = PlayerLifeState.Alive;
            Health = reviveHealth;
            ReviveProgress = 0f;
            _controller?.SetMovementState(MovementState.Idle);
            GameEvents.RaiseLocalDownedChanged(false);
        }

        // Called by the server when the match ends or the player respawns (next match).
        public void ResetForNewMatch()
        {
            if (!Object.HasStateAuthority) return;
            Health = maxHealth;
            Armor = 0f;
            LifeState = PlayerLifeState.Alive;
            ReviveProgress = 0f;
        }

        public void SetPlayerName(string displayName) => _playerName = displayName;

        // ---------------------------------------------------------------- render

        private void OnHealthChangedRender()
        {
            if (Object.HasInputAuthority)
                GameEvents.RaiseLocalHealthChanged(Health, maxHealth, Armor, maxArmor);
        }
    }
}
