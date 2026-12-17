using UnityEngine;

namespace SlotGame.Systems
{
    /// <summary>
    /// Central place for all sound. Uses one source for one-shots and a dedicated looping source for the reel
    /// whir so it can be started/stopped cleanly. Mute state is remembered between sessions.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const string MutePrefKey = "SlotGame.Muted";

        [Header("Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource loopSource;

        [Header("Clips")]
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip lever;
        [SerializeField] private AudioClip spinLoop;
        [SerializeField] private AudioClip reelStop;
        [SerializeField] private AudioClip winSmall;
        [SerializeField] private AudioClip winBig;
        [SerializeField] private AudioClip lose;
        [SerializeField] private AudioClip coin;
        [SerializeField] private AudioClip error;

        public static AudioManager Instance { get; private set; }
        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            ApplyMute();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayClick() => PlayOneShot(click, 0.8f);
        public void PlayLever() => PlayOneShot(lever, 1f);
        public void PlayReelStop() => PlayOneShot(reelStop, 0.9f);
        public void PlayWin(bool big) => PlayOneShot(big ? winBig : winSmall, 1f);
        public void PlayLose() => PlayOneShot(lose, 0.7f);
        public void PlayCoin() => PlayOneShot(coin, 0.6f);
        public void PlayError() => PlayOneShot(error, 0.7f);

        public void StartSpinLoop()
        {
            if (loopSource == null || spinLoop == null) return;
            loopSource.clip = spinLoop;
            loopSource.loop = true;
            if (!loopSource.isPlaying) loopSource.Play();
        }

        public void StopSpinLoop()
        {
            if (loopSource != null && loopSource.isPlaying) loopSource.Stop();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMute();
        }

        private void ApplyMute()
        {
            if (sfxSource != null) sfxSource.mute = IsMuted;
            if (loopSource != null) loopSource.mute = IsMuted;
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (clip == null || sfxSource == null) return; // missing clip must never break gameplay
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
