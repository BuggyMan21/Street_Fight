using UnityEngine;

namespace VibeFighter
{
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private GameAssetRegistry registry;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        private const string PrefMusic = "VF_MusicVol";
        private const string PrefSfx = "VF_SfxVol";
        private const string PrefMuted = "VF_Muted";

        public float MusicVolume { get; private set; } = 0.45f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool Muted { get; private set; }

        private float _duckMultiplier = 1f;
        private Coroutine _duckCoroutine;

        public void Initialize(GameAssetRegistry assetRegistry)
        {
            registry = assetRegistry;
            EnsureSources();
            LoadSettings();
            ApplyVolumes();
        }

        void Awake()
        {
            EnsureSources();
            LoadSettings();
            ApplyVolumes();
        }

        void EnsureSources()
        {
            if (musicSource == null)
            {
                var go = new GameObject("MusicSource");
                go.transform.SetParent(transform, false);
                musicSource = go.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
            }

            if (sfxSource == null)
            {
                var go = new GameObject("SfxSource");
                go.transform.SetParent(transform, false);
                sfxSource = go.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }
        }

        void LoadSettings()
        {
            MusicVolume = PlayerPrefs.GetFloat(PrefMusic, 0.45f);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfx, 0.85f);
            Muted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMusic, MusicVolume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfx, SfxVolume);
            ApplyVolumes();
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(PrefMuted, Muted ? 1 : 0);
            ApplyVolumes();
        }

        public void ResetDefaults()
        {
            SetMusicVolume(0.45f);
            SetSfxVolume(0.85f);
            SetMuted(false);
        }

        public void SetPausedDuck(bool paused)
        {
            _duckMultiplier = paused ? 0.5f : 1f;
            ApplyVolumes();
        }

        public void DuckBrief(float durationSeconds = 0.55f)
        {
            if (_duckCoroutine != null) StopCoroutine(_duckCoroutine);
            _duckCoroutine = StartCoroutine(DuckRoutine(durationSeconds));
        }

        System.Collections.IEnumerator DuckRoutine(float duration)
        {
            _duckMultiplier = 0.35f;
            ApplyVolumes();
            yield return Ease.Delay(duration, true);
            _duckMultiplier = 1f;
            ApplyVolumes();
            _duckCoroutine = null;
        }

        void ApplyVolumes()
        {
            float m = Muted ? 0f : MusicVolume * _duckMultiplier * 0.55f;
            if (musicSource != null) musicSource.volume = m;
            if (sfxSource != null) sfxSource.volume = Muted ? 0f : SfxVolume;
        }

        public void StartMusic()
        {
            if (registry == null || registry.bgmRooftop == null || musicSource == null) return;
            if (musicSource.clip != registry.bgmRooftop)
            {
                musicSource.clip = registry.bgmRooftop;
            }
            ApplyVolumes();
            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        public void PlayUiClick() => PlaySfx(registry != null ? registry.uiClick : null, 0.7f, 0.05f);

        public void PlayUiConfirm()
        {
            var clip = registry != null && registry.uiConfirmOriginal != null ? registry.uiConfirmOriginal : (registry != null ? registry.uiClick : null);
            PlaySfx(clip, 0.75f, 0.02f);
        }

        public void PlayJump() => PlaySfx(registry != null ? registry.jump : null, 0.65f, 0.06f);
        public void PlaySwing(bool heavy) => PlaySfx(registry != null ? (heavy ? registry.heavySwing : registry.lightSwing) : null, heavy ? 0.7f : 0.55f, 0.07f);
        public void PlayHit(bool heavy) => PlaySfx(registry != null ? (heavy ? registry.hitHeavy : registry.hitLight) : null, heavy ? 0.9f : 0.75f, 0.07f);
        public void PlayBlock() => PlaySfx(registry != null ? registry.block : null, 0.75f, 0.06f);

        public void PlaySpecialCharge()
        {
            DuckBrief(0.8f);
            PlaySfx(registry != null ? registry.specialCharge : null, 0.85f, 0.02f);
        }

        public void PlayKo()
        {
            DuckBrief(0.9f);
            PlaySfx(registry != null ? registry.ko : null, 0.95f, 0f);
        }

        public void PlayRoundStart() => PlaySfx(registry != null ? registry.roundStart : null, 0.75f, 0f);
        public void PlayVictory() => PlaySfx(registry != null ? registry.victory : null, 0.85f, 0f);

        void PlaySfx(AudioClip clip, float baseVol, float pitchJitter)
        {
            if (clip == null || sfxSource == null || Muted || SfxVolume <= 0.001f) return;
            sfxSource.pitch = pitchJitter > 0f ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
            sfxSource.PlayOneShot(clip, baseVol * SfxVolume);
        }
    }
}
