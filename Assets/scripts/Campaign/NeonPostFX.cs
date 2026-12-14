using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonVeil
{
    // Screen-level look for each chapter: bloom on the neon, a colour grade, a soft
    // vignette and fine grain, plus short reactions to play (hurt, low health,
    // Phase Strike, heavy hits, death). Built at runtime, so scenes need no profile
    // assets. Reduced motion drops the distortion pulses; Screen effects OFF
    // removes everything.
    [DefaultExecutionOrder(-50)]
    public sealed class NeonPostFX : MonoBehaviour
    {
        private struct Look
        {
            public float bloom, threshold, scatter, contrast, saturation, exposure, vignette, grain;
            public Color bloomTint, shadows, highlights, filter;
        }

        // Dead District: cold steel and sodium lamps. Transit: wet cyan with amber
        // signal light. Core: violet bio-glow against cyan machinery.
        private static readonly Look[] Looks =
        {
            new Look { bloom = .55f, threshold = .92f, scatter = .66f, contrast = 14f, saturation = 6f, exposure = .05f,
                vignette = .30f, grain = .14f, bloomTint = new Color(.85f, .95f, 1f),
                shadows = new Color(.42f, .52f, .60f), highlights = new Color(.62f, .52f, .40f), filter = Color.white },
            new Look { bloom = .62f, threshold = .9f, scatter = .68f, contrast = 12f, saturation = 4f, exposure = .04f,
                vignette = .28f, grain = .12f, bloomTint = new Color(.8f, .96f, 1f),
                shadows = new Color(.40f, .54f, .60f), highlights = new Color(.60f, .54f, .42f), filter = new Color(.97f, 1f, 1f) },
            new Look { bloom = .78f, threshold = .88f, scatter = .7f, contrast = 15f, saturation = 10f, exposure = .03f,
                vignette = .32f, grain = .12f, bloomTint = new Color(.9f, .85f, 1f),
                shadows = new Color(.52f, .44f, .62f), highlights = new Color(.46f, .58f, .62f), filter = Color.white },
        };

        private static NeonPostFX active;
        private Volume volume;
        private Bloom bloom;
        private ColorAdjustments color;
        private Vignette vignette;
        private ChromaticAberration aberration;
        private LensDistortion lens;
        private Look look;
        private ChapterGame game;
        private Subject09Controller player;
        private float hurt, phase, impact, death;

        public static void Hurt() { if (active != null) active.hurt = 1f; }
        public static void Phase() { if (active != null) active.phase = 1f; }
        public static void Impact(float strength) { if (active != null) active.impact = Mathf.Max(active.impact, Mathf.Clamp01(strength)); }

        private void Awake()
        {
            active = this;
            game = GetComponent<ChapterGame>();
            int chapter = game != null ? Mathf.Clamp(game.LevelIndex, 0, Looks.Length - 1) : 0;
            look = Looks[chapter];
            Build();
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
            if (volume != null && volume.sharedProfile != null) Destroy(volume.sharedProfile);
        }

        private void Build()
        {
            var host = new GameObject("Neon Veil screen effects");
            host.transform.SetParent(transform, false);
            volume = host.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Neon Veil runtime look";
            volume.sharedProfile = profile;

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(look.threshold);
            bloom.intensity.Override(look.bloom);
            bloom.scatter.Override(look.scatter);
            bloom.tint.Override(look.bloomTint);
            bloom.highQualityFiltering.Override(true);

            color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(look.contrast);
            color.saturation.Override(look.saturation);
            color.postExposure.Override(look.exposure);
            color.colorFilter.Override(look.filter);

            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(look.shadows);
            split.highlights.Override(look.highlights);
            split.balance.Override(10f);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(look.vignette);
            vignette.smoothness.Override(.42f);
            vignette.color.Override(Color.black);

            aberration = profile.Add<ChromaticAberration>(true);
            aberration.intensity.Override(.04f);

            lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(look.grain);
            grain.response.Override(.85f);
        }

        private void Start()
        {
            player = FindAnyObjectByType<Subject09Controller>();
            EnableOnCameras();
        }

        private static void EnableOnCameras()
        {
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                var data = camera.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }

        private void LateUpdate()
        {
            volume.weight = PlayOptions.ScreenEffects ? 1f : 0f;
            if (!PlayOptions.ScreenEffects) return;

            float dt = Time.unscaledDeltaTime;
            hurt = Mathf.MoveTowards(hurt, 0f, dt / .55f);
            phase = Mathf.MoveTowards(phase, 0f, dt / .24f);
            impact = Mathf.MoveTowards(impact, 0f, dt / .3f);
            bool dead = player != null && player.IsDead;
            death = Mathf.MoveTowards(death, dead ? 1f : 0f, dt / (dead ? 1.3f : .2f));

            // Low health: a slow red heartbeat at the screen edges.
            float low = 0f;
            if (player != null && !dead && player.MaximumHealth > 1 && player.CurrentHealth == 1)
            {
                float beat = Mathf.Repeat(Time.unscaledTime * 1.15f, 1f);
                low = .55f + .45f * Mathf.Exp(-beat * 7f) + .25f * Mathf.Exp(-Mathf.Abs(beat - .22f) * 12f);
            }

            float red = Mathf.Max(hurt, low * .75f);
            vignette.intensity.value = look.vignette + .2f * hurt + .1f * low + .12f * death;
            vignette.color.value = Color.Lerp(Color.black, new Color(.6f, .02f, .06f), red);

            bool still = PlayOptions.QuietMotion;
            aberration.intensity.value = .04f + (still ? 0f : .42f * hurt + .55f * phase + .3f * impact);
            lens.intensity.value = still ? 0f : -.16f * Ease(phase);

            bloom.intensity.value = look.bloom + .7f * impact;
            color.saturation.value = look.saturation - 75f * death;
            color.postExposure.value = look.exposure - .35f * death;
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);
    }
}
