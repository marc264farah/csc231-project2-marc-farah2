using UnityEngine;

namespace NeonVeil
{
    public class NeonAudio : MonoBehaviour
    {
        public enum Cue { Jump, Land, Collect, Hurt, Win, Attack, Phase, Death, Parry, Shot, BossDefeat, Resonance, FootstepLeft, FootstepRight, ParryImpact, CoreSeal, ShieldOn, Absorb, BreakReady, Scan, Alarm, Motor, Press, Blue, BlueTwo, Sweep, Rift, Rumble, HazardWarning }
        private SignalBank signals;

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
        [SerializeField] private AudioClip coreSeal;

        [Header("Adaptive music")]
        [SerializeField] private AudioClip intensityLoop;
        [SerializeField, Range(0f, .4f)] private float intensityGain = .18f;
        private AudioSource intensityMusic;
        private ChapterGame chapter;
        private RailwardenBoss railwarden;
        private VeilheartBoss veilheart;
        private Subject09Controller listener;
        private CampaignEnemy[] musicEnemies = new CampaignEnemy[0];
        private ChapterEnemy[] districtEnemies = new ChapterEnemy[0];
        private TransitTurret[] musicTurrets = new TransitTurret[0];

        public float MusicIntensity { get; private set; }


        private const string VolumeKey = "NeonVeil.Volume";
        private const string MusicKey = "NeonVeil.MusicVolume";
        private const string EffectsKey = "NeonVeil.SfxVolume";
        private bool duckMusic;
        // Purge Control announcements lower the music while they speak.
        public bool VoiceSpeaking { get; set; }
        private float voiceDuck = 1f;
        private float focusUntil, focus, nextShotAt, nextImpactAt, nextScanAt, nearbyMix;
        private const string MutedKey = "NeonVeil.Muted";

        public static NeonAudio Instance { get; private set; }
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }
        public float Volume => MusicVolume;
        public bool Muted { get; private set; }

        private void Awake()
        {
            Instance = this;
            signals = new SignalBank();
            if (intensityLoop != null)
            {
                intensityMusic = gameObject.AddComponent<AudioSource>();
                intensityMusic.clip = intensityLoop;
                intensityMusic.loop = true;
                intensityMusic.playOnAwake = false;
                intensityMusic.spatialBlend = 0f;
                intensityMusic.volume = 0f;
            }
            float legacy = PlayerPrefs.GetFloat(VolumeKey, 0.72f);
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, legacy));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, legacy));
            Muted = PlayerPrefs.GetInt(MutedKey, 0) != 0;
            ApplySettings();
        }

        private void Start()
        {
            // Authored patrols stay in the scene. Portal waves use the boss mix.
            musicEnemies = FindObjectsByType<CampaignEnemy>(FindObjectsInactive.Include);
            districtEnemies = FindObjectsByType<ChapterEnemy>(FindObjectsInactive.Include);
            musicTurrets = FindObjectsByType<TransitTurret>(FindObjectsInactive.Include);
            chapter = FindAnyObjectByType<ChapterGame>();
            listener = FindAnyObjectByType<Subject09Controller>();
            railwarden = FindAnyObjectByType<RailwardenBoss>();
            veilheart = FindAnyObjectByType<VeilheartBoss>();
            if (music != null && music.clip != null)
            {
                music.time = 0f;
                music.Play();
            }
        }

        private void OnDestroy()
        {
            signals?.Release();
            if (Instance == this) Instance = null;
        }

        public void Play(Cue cue) => Play(cue, 1f);

        public void Play(Cue cue, float gain)
        {
            // Keep the warning, impact and parry transients audible over the combat loop.
            if (cue == Cue.Blue || cue == Cue.BlueTwo || cue == Cue.ParryImpact ||
                cue == Cue.HazardWarning || cue == Cue.Hurt || cue == Cue.Alarm || cue == Cue.CoreSeal)
                focusUntil = Time.unscaledTime + (cue == Cue.CoreSeal ? 1.25f : .32f);
            if (cue == Cue.Shot)
            {
                if (Time.time < nextShotAt) return;
                nextShotAt = Time.time + .055f;
            }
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
                Cue.CoreSeal => coreSeal,
                Cue.FootstepLeft => NextFootstep(footstepLeft),
                Cue.FootstepRight => NextFootstep(footstepRight),
                Cue.Shot => shot != null ? shot : attack,
                Cue.BossDefeat => bossDefeat != null ? bossDefeat : death,
                _ => signals?.Get(cue)
            };
            if (cue == Cue.Win) { duckMusic = true; ApplySettings(); }

            if (effects == null || clip == null) return;
            gain = Mathf.Clamp01(gain);
            float level = cue switch
            {
                Cue.FootstepLeft or Cue.FootstepRight => .4f,
                Cue.Shot => .62f,
                Cue.Jump or Cue.Attack or Cue.Collect => .76f,
                Cue.Phase or Cue.Land or Cue.Parry => .84f,
                _ => 1f
            };
            effects.PlayOneShot(clip, gain * level);
            if ((cue == Cue.Land || cue == Cue.Hurt) && metalImpact != null)
                effects.PlayOneShot(metalImpact, gain * (cue == Cue.Land ? .28f : .22f));
            if (cue == Cue.Collect && collectResonance != null)
                effects.PlayOneShot(collectResonance, 0.42f);
        }

        public void PlayBladeImpact(bool finisher = false)
        {
            if (effects == null || Time.time < nextImpactAt) return;
            nextImpactAt = Time.time + .06f;
            if (metalImpact != null) effects.PlayOneShot(metalImpact, finisher ? .42f : .28f);
        }

        private void Update()
        {
            float target = 0f;
            bool playing = chapter != null && chapter.CanPlay && listener != null && !listener.IsDead;
            if (playing && Time.time >= nextScanAt)
            {
                nextScanAt = Time.time + .15f;
                foreach (var enemy in musicEnemies)
                {
                    if (enemy == null || !enemy.isActiveAndEnabled || enemy.GetComponent<EnemyHealth>().IsDefeated) continue;
                    Vector2 distance = enemy.transform.position - listener.transform.position;
                    if (Mathf.Abs(distance.x) < 10f && Mathf.Abs(distance.y) < 5f) { target = .38f; break; }
                }
                foreach (var enemy in districtEnemies)
                {
                    if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDefeated) continue;
                    Vector2 distance = enemy.transform.position - listener.transform.position;
                    if (Mathf.Abs(distance.x) < 10f && Mathf.Abs(distance.y) < 5f) { target = Mathf.Max(target, .38f); break; }
                }
                foreach (var turret in musicTurrets)
                {
                    if (turret == null || !turret.isActiveAndEnabled || turret.GetComponent<EnemyHealth>().IsDefeated) continue;
                    Vector2 distance = turret.transform.position - listener.transform.position;
                    if (Mathf.Abs(distance.x) < 11f && Mathf.Abs(distance.y) < 4f) { target = Mathf.Max(target, .38f); break; }
                }
                nearbyMix = target;
            }
            if (playing)
            {
                target = nearbyMix;
                if (railwarden != null && railwarden.IsActive && !railwarden.IsDefeated) target = .72f;
                if (veilheart != null && veilheart.IsActive && !veilheart.IsDefeated) target = veilheart.Phase == 2 ? 1f : .72f;
            }
            bool priority = Time.unscaledTime < focusUntil;
            focus = Mathf.MoveTowards(focus, priority ? 1f : 0f, Time.unscaledDeltaTime * (priority ? 18f : 3f));
            MusicIntensity = Mathf.MoveTowards(MusicIntensity, target, Time.unscaledDeltaTime * (target > MusicIntensity ? .8f : .45f));
            if (intensityMusic != null)
            {
                if (playing && !intensityMusic.isPlaying)
                {
                    if (intensityMusic.time > 0f) intensityMusic.UnPause();
                    else intensityMusic.Play();
                }
                else if (!playing && intensityMusic.isPlaying) intensityMusic.Pause();
            }
            voiceDuck = Mathf.MoveTowards(voiceDuck, VoiceSpeaking ? .42f : 1f, Time.unscaledDeltaTime * 2.5f);
            ApplySettings();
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
                music.volume = MusicVolume * voiceDuck * (duckMusic ? .18f : (.85f - .08f * MusicIntensity) * (1f - .28f * focus));
                music.mute = Muted;
            }
            if (intensityMusic != null)
            {
                intensityMusic.volume = MusicVolume * voiceDuck * intensityGain * MusicIntensity * (duckMusic ? 0f : 1f - .36f * focus);
                intensityMusic.mute = Muted;
            }
            if (effects != null)
            {
                effects.volume = EffectsVolume * 0.80f;
                effects.mute = false;
            }
        }
    }
}
