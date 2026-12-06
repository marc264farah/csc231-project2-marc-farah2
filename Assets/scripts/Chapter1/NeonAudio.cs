using UnityEngine;

namespace NeonVeil
{
    public class NeonAudio : MonoBehaviour
    {
        public enum Cue { Jump, Land, Collect, Hurt, Win, Attack, Phase, Death, Parry, Shot, BossDefeat, Resonance, FootstepLeft, FootstepRight, ParryImpact }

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
        [SerializeField] private AudioClip parryImpact;
        [SerializeField] private AudioClip resonance;
        [SerializeField] private AudioClip footstepLeft;
        [SerializeField] private AudioClip footstepRight;
        [SerializeField] private AudioClip[] footstepVariations;
        private int footstepIndex;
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
                Cue.Parry => parry,
                Cue.ParryImpact => parryImpact,
                Cue.Resonance => resonance,
                Cue.FootstepLeft => NextFootstep(footstepLeft),
                Cue.FootstepRight => NextFootstep(footstepRight),
                Cue.Shot => shot != null ? shot : attack,
                Cue.BossDefeat => bossDefeat != null ? bossDefeat : death,
                _ => null
            };
            if (cue == Cue.Win) { duckMusic = true; ApplySettings(); }

            if (effects == null || clip == null) return;
            effects.PlayOneShot(clip, cue == Cue.FootstepLeft || cue == Cue.FootstepRight ? .45f : 1f);
            if ((cue == Cue.Land || cue == Cue.Hurt) && metalImpact != null)
                effects.PlayOneShot(metalImpact, cue == Cue.Land ? 0.32f : 0.26f);
            if (cue == Cue.Collect && collectResonance != null)
                effects.PlayOneShot(collectResonance, 0.42f);
        }

        private AudioClip NextFootstep(AudioClip fallback)
        {
            if (footstepVariations == null || footstepVariations.Length == 0) return fallback;
            AudioClip clip = footstepVariations[footstepIndex];
            footstepIndex = (footstepIndex + 1) % footstepVariations.Length;
            return clip != null ? clip : fallback;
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
