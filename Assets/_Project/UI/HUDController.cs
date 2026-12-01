// Isolated: Battle Zone — HUD controller
// Binds the in-game HUD to GameEvents. All values arrive through events;
// this script never reads game state directly except for the local player
// reference it needs for the minimap.
// Inspector setup: child of the in-game Canvas. Assign the bars, texts and
// panels below. The actual Canvas layout (positions, art) is an Editor
// step — this script only wires data to UI elements.

using System.Collections.Generic;
using IsolatedBattleZone.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IsolatedBattleZone.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Health & armor")]
        [SerializeField] private Slider healthBar;
        [SerializeField] private Slider armorBar;
        [SerializeField] private Text healthText;

        [Header("Weapon")]
        [SerializeField] private Text weaponNameText;
        [SerializeField] private Text ammoText;

        [Header("Match")]
        [SerializeField] private Text aliveText;
        [SerializeField] private Text zoneTimerText;
        [SerializeField] private Text killFeedText;

        [Header("Zone warning")]
        [SerializeField] private GameObject zoneWarningPanel;
        [SerializeField] private Image outsideZoneVignette;

        [Header("Minimap (Editor-assigned RenderTexture from a top-down camera)")]
        [SerializeField] private RawImage minimapImage;

        private readonly Queue<string> _killFeed = new Queue<string>();
        private const int KillFeedMaxLines = 4;

        private void OnEnable()
        {
            GameEvents.OnLocalHealthChanged += OnHealthChanged;
            GameEvents.OnLocalWeaponChanged += OnWeaponChanged;
            GameEvents.OnAliveCountChanged += OnAliveCountChanged;
            GameEvents.OnSafeZoneWarning += OnZoneWarning;
            GameEvents.OnSafeZoneChanged += OnZoneChanged;
            GameEvents.OnLocalPlayerOutsideZone += OnOutsideZone;
            GameEvents.OnPlayerEliminated += OnPlayerEliminated;
            GameEvents.OnMatchEnded += OnMatchEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnLocalHealthChanged -= OnHealthChanged;
            GameEvents.OnLocalWeaponChanged -= OnWeaponChanged;
            GameEvents.OnAliveCountChanged -= OnAliveCountChanged;
            GameEvents.OnSafeZoneWarning -= OnZoneWarning;
            GameEvents.OnSafeZoneChanged -= OnZoneChanged;
            GameEvents.OnLocalPlayerOutsideZone -= OnOutsideZone;
            GameEvents.OnPlayerEliminated -= OnPlayerEliminated;
            GameEvents.OnMatchEnded -= OnMatchEnded;
        }

        private void OnHealthChanged(float health, float maxHealth, float armor, float maxArmor)
        {
            if (healthBar != null)
            {
                healthBar.maxValue = maxHealth;
                healthBar.value = health;
            }
            if (armorBar != null)
            {
                armorBar.maxValue = maxArmor;
                armorBar.value = armor;
            }
            if (healthText != null)
                healthText.text = $"{Mathf.CeilToInt(health)}";
        }

        private void OnWeaponChanged(int weaponId, int mag, int reserve)
        {
            if (weaponNameText != null)
                weaponNameText.text = Weapons.WeaponDatabase.DisplayName(weaponId);
            if (ammoText != null)
                ammoText.text = $"{mag} / {reserve}";
        }

        private void OnAliveCountChanged(int alive)
        {
            if (aliveText != null)
                aliveText.text = $"Alive: {alive}";
        }

        private void OnZoneWarning(float seconds)
        {
            if (zoneWarningPanel != null)
                zoneWarningPanel.SetActive(true);
            if (zoneTimerText != null)
                zoneTimerText.text = $"Zone shrinks in {Mathf.CeilToInt(seconds)}s";
        }

        private void OnZoneChanged(Vector3 centre, float radius)
        {
            if (zoneWarningPanel != null)
                zoneWarningPanel.SetActive(false);
            if (zoneTimerText != null)
                zoneTimerText.text = $"Zone: {Mathf.RoundToInt(radius)}m";
            // Minimap circle rendering reads the same values from
            // GameEvents.OnSafeZoneChanged via the MinimapController (Stage 2).
        }

        private void OnOutsideZone(bool outside)
        {
            if (outsideZoneVignette != null)
                outsideZoneVignette.enabled = outside;
        }

        private void OnPlayerEliminated(string victim, string killer, int weaponId, bool headshot, bool downed)
        {
            string weapon = Weapons.WeaponDatabase.DisplayName(weaponId);
            string line = downed
                ? $"{killer} downed {victim}"
                : $"{killer} [{weapon}] {victim}";
            _killFeed.Enqueue(line);
            while (_killFeed.Count > KillFeedMaxLines) _killFeed.Dequeue();
            if (killFeedText != null)
                killFeedText.text = string.Join("\n", _killFeed);
        }

        private void OnMatchEnded(string winner, bool localWon)
        {
            if (zoneTimerText != null)
                zoneTimerText.text = localWon ? "VICTORY!" : $"Winner: {winner}";
        }
    }
}
