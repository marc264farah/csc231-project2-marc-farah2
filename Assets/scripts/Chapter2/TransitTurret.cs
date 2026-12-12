using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(EnemyHealth))]
    public class TransitTurret : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private TransitProjectile projectilePrefab;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Transform aimPivot;
        [SerializeField] private SpriteRenderer gunVisual;
        [SerializeField] private bool training;
        [SerializeField] private bool reflectionOnly;
        [SerializeField] private float detectionRange = 13f;
        [SerializeField] private float chargeTime = .8f;
        [SerializeField] private float interval = 1.35f;
        [SerializeField] private float initialDelay = 1.5f;
        private EnemyHealth health;
        private bool charging;
        private bool reflectedDamage;
        private float nextShot;
        private int facing = -1;
        private Vector3 restPosition;
        private float recoilUntil;
        public bool IsTraining => training;
        public bool BlocksNormalDamage => (training || reflectionOnly) && !reflectedDamage;

        private void Awake() { restPosition = visual.transform.localPosition; health = GetComponent<EnemyHealth>(); nextShot = Time.time + initialDelay; }
        private void Update()
        {
            if (!game.CanPlay || health.IsDefeated) return;
            Vector2 toPlayer = player.transform.position - transform.position;
            if (Mathf.Abs(toPlayer.x) > detectionRange || Mathf.Abs(toPlayer.y) > 4f)
            {
                // Reacquiring the player always gives the full warning before firing.
                if (charging || recoilUntil > 0) ClearAim();
                return;
            }
            facing = toPlayer.x < 0f ? -1 : 1;
            // The imported turret points left; its muzzle and sprite share facing.
            visual.flipX = facing > 0;
            Vector2 aimPoint = player.GetComponent<Collider2D>().bounds.center;
            if (aimPivot != null)
            {
                Vector2 direction = aimPoint - (Vector2)aimPivot.position;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                aimPivot.localRotation = Quaternion.Euler(0, 0, Mathf.DeltaAngle(facing > 0 ? 0 : 180, angle));
                gunVisual.flipX = facing > 0;
            }
            visual.transform.localPosition = restPosition + Vector3.right * (Time.time < recoilUntil ? -facing * 0.12f : 0f);
            if (!charging && Time.time >= nextShot)
            {
                charging = true;
                nextShot = Time.time + chargeTime;
            }
            visual.color = charging ? Color.Lerp(Color.white, new Color(1f, 0.65f, 0.2f), Mathf.Clamp01(1f - (nextShot - Time.time) / Mathf.Max(.01f, chargeTime))) : Color.white;
            if (gunVisual != null) gunVisual.color = visual.color;
            if (charging && Time.time >= nextShot)
            {
                Vector2 muzzle = aimPivot != null ? (Vector2)aimPivot.TransformPoint(new Vector3(facing * 1.12f, 0, 0)) : (Vector2)transform.position + new Vector2(facing * 1.12f, .9f);
                var shot = Instantiate(projectilePrefab, muzzle, Quaternion.identity);
                Vector2 aim = aimPoint - muzzle;
                shot.Launch(game, aim, training ? 5f : 8f, training ? 0 : 1, this, null);
                recoilUntil = Time.time + 0.15f;
                NeonAudio.Instance?.Play(NeonAudio.Cue.Shot);
                charging = false;
                nextShot = Time.time + interval;
            }
        }

        public void ReceiveReflection()
        {
            reflectedDamage = true;
            health.TakeDamage(training ? 100 : 3);
            reflectedDamage = false;
            player.GetComponent<Subject09Presentation>()?.PlayImpact(transform.position + Vector3.up * 0.6f);
        }
        private void ClearAim()
        {
            charging = false;
            recoilUntil = 0f;
            visual.transform.localPosition = restPosition;
            visual.color = Color.white;
            if (gunVisual != null) gunVisual.color = Color.white;
        }
        public void ResetEncounter()
        {
            if (!health.IsDefeated) ClearAim();
            nextShot = Time.time + initialDelay;
        }
        public void OnDefeated() { visual.color = new Color(.3f, .4f, .45f); if (gunVisual != null) gunVisual.color = visual.color; }
    }
}
