using UnityEngine;

namespace NeonVeil
{
    public class NeonAudio : MonoBehaviour
    {
        public enum Cue { Jump, Land, Collect, Hurt, Win, Attack, Phase, Death, Parry, Shot, BossDefeat }

        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip jump;
        [SerializeField] private AudioClip land;
        [SerializeField] private AudioClip collect;
        [SerializeField] private AudioClip hurt;
        [SerializeField] private AudioClip death;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip attack;
        [SerializeField] private AudioClip phase;
        [SerializeField] private AudioClip parry;
        [SerializeField] private AudioClip shot;
        [SerializeField] private AudioClip bossDefeat;
        [SerializeField] private AudioClip metalImpact;
        [SerializeField] private AudioClip collectResonance;

        private const string VolumeKey = "NeonVeil.Volume";
        private const string MusicKey = "NeonVeil.MusicVolume";
        private const string EffectsKey = "NeonVeil.SfxVolume";
        private bool duckMusic;
        private const string MutedKey = "NeonVeil.Muted";

        public static NeonAudio Instance { get; private set; }
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }
        public float Volume => MusicVolume;
        public bool Muted { get; private set; }

        private void Awake()
        {
            Instance = this;
            float legacy = PlayerPrefs.GetFloat(VolumeKey, 0.72f);
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, legacy));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, legacy));
            Muted = PlayerPrefs.GetInt(MutedKey, 0) != 0;
            ApplySettings();
        }

        private void Start()
        {
            if (music != null && music.clip != null)
            {
                music.time = 0f;
                music.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(Cue cue)
        {
            AudioClip clip = cue switch
            {
                Cue.Jump => jump,
                Cue.Land => land,
                Cue.Collect => collect,
                Cue.Hurt => hurt,
                Cue.Death => death,
                Cue.Win => win,
                Cue.Attack => attack,
                Cue.Phase => phase,
                Cue.Parry => parry != null ? parry : phase,
                Cue.Shot => shot != null ? shot : attack,
                Cue.BossDefeat => bossDefeat != null ? bossDefeat : death,
                _ => null
            };
            if (cue == Cue.Win) { duckMusic = true; ApplySettings(); }

            if (effects == null || clip == null) return;
            effects.PlayOneShot(clip);
            if ((cue == Cue.Land || cue == Cue.Hurt || cue == Cue.Parry) && metalImpact != null)
                effects.PlayOneShot(metalImpact, cue == Cue.Land ? 0.32f : 0.26f);
            if (cue == Cue.Collect && collectResonance != null)
                effects.PlayOneShot(collectResonance, 0.42f);
        }

        public void SetVolume(float volume) { SetMusicVolume(volume); }

        public void SetMusicVolume(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume); PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            ApplySettings(); PlayerPrefs.Save();
        }

        public void SetEffectsVolume(float volume)
        {
            EffectsVolume = Mathf.Clamp01(volume); PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
            ApplySettings(); PlayerPrefs.Save();
        }

        public void ResumeMusicAfterInteraction()
        {
            if (music != null && music.clip != null && !music.isPlaying) music.Play();
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(MutedKey, Muted ? 1 : 0);
            ApplySettings(); PlayerPrefs.Save();
        }

        private void ApplySettings()
        {
            if (music != null)
            {
                music.volume = MusicVolume * (duckMusic ? 0.18f : 0.85f);
                music.mute = Muted;
            }
            if (effects != null)
            {
                effects.volume = EffectsVolume * 0.80f;
                effects.mute = false;
            }
        }
    }
}
