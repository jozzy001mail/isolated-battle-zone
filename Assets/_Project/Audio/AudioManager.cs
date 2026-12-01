// Isolated: Battle Zone — Audio manager
// Pooled one-shot SFX + UI sounds. Clips are assigned in the Inspector
// (no audio files are shipped in Stage 1 — that is an asset step).
// Gameplay sounds are triggered from GameEvents so the audio layer never
// reads game state directly.
// Inspector setup: a GameObject in the bootstrap scene, DontDestroyOnLoad.
// Assign clips; set PoolSize to cover simultaneous shots (8-12 is enough).

using System.Collections.Generic;
using IsolatedBattleZone.Core;
using UnityEngine;

namespace IsolatedBattleZone.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Pool")]
        [SerializeField] private int poolSize = 12;

        [Header("Clips (Editor-assigned)")]
        [SerializeField] private AudioClip hitmarkerSound;
        [SerializeField] private AudioClip eliminationSound;
        [SerializeField] private AudioClip zoneWarningSound;
        [SerializeField] private AudioClip uiClickSound;
        [SerializeField] private AudioClip victorySound;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.6f;

        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private int _nextSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            for (int i = 0; i < poolSize; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                _pool.Add(source);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnHitConfirmed += OnHitConfirmed;
            GameEvents.OnPlayerEliminated += OnPlayerEliminated;
            GameEvents.OnSafeZoneWarning += OnZoneWarning;
            GameEvents.OnMatchEnded += OnMatchEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnHitConfirmed -= OnHitConfirmed;
            GameEvents.OnPlayerEliminated -= OnPlayerEliminated;
            GameEvents.OnSafeZoneWarning -= OnZoneWarning;
            GameEvents.OnMatchEnded -= OnMatchEnded;
        }

        public void PlaySfx(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip == null) return;
            AudioSource source = _pool[_nextSource];
            _nextSource = (_nextSource + 1) % _pool.Count;
            source.transform.position = position;
            source.clip = clip;
            source.volume = sfxVolume * volume;
            source.spatialBlend = 0.8f;
            source.Play();
        }

        public void PlayUiSound(AudioClip clip)
        {
            if (clip == null) clip = uiClickSound;
            if (clip == null) return;
            AudioSource source = _pool[_nextSource];
            _nextSource = (_nextSource + 1) % _pool.Count;
            source.clip = clip;
            source.volume = uiVolume;
            source.spatialBlend = 0f;
            source.Play();
        }

        private void OnHitConfirmed(bool headshot, bool elimination)
        {
            if (hitmarkerSound != null)
                PlayUiSound(hitmarkerSound);
        }

        private void OnPlayerEliminated(string victim, string killer, int weaponId, bool headshot, bool downed)
        {
            if (!downed && eliminationSound != null)
                PlayUiSound(eliminationSound);
        }

        private void OnZoneWarning(float seconds)
        {
            if (zoneWarningSound != null)
                PlayUiSound(zoneWarningSound);
        }

        private void OnMatchEnded(string winner, bool localWon)
        {
            if (localWon && victorySound != null)
                PlayUiSound(victorySound);
        }
    }
}
