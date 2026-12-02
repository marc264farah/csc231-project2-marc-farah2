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
        [SerializeField] private bool training;
        [SerializeField] private bool reflectionOnly;
        [SerializeField] private float detectionRange = 13f;
        [SerializeField] private float chargeTime = 1.2f;
        [SerializeField] private float interval = 2.6f;
        private EnemyHealth health;
        private bool charging;
        private bool reflectedDamage;
        private float nextShot;
        private int facing = -1;
        private Vector3 restPosition;
        private float recoilUntil;
        public bool BlocksNormalDamage => (training || reflectionOnly) && !reflectedDamage;

        private void Awake() { restPosition = visual.transform.localPosition; health = GetComponent<EnemyHealth>(); nextShot = Time.time + 1.5f; }
        private void Update()
        {
            if (!game.CanPlay || health.IsDefeated) return;
            Vector2 toPlayer = player.transform.position - transform.position;
            if (Mathf.Abs(toPlayer.x) > detectionRange || Mathf.Abs(toPlayer.y) > 4f) return;
            facing = toPlayer.x < 0f ? -1 : 1;
            // The imported turret points left; its muzzle and sprite share facing.
            visual.flipX = facing > 0;
            visual.transform.localPosition = restPosition + Vector3.right * (Time.time < recoilUntil ? -facing * 0.12f : 0f);
            if (!charging && Time.time >= nextShot)
            {
                charging = true;
                nextShot = Time.time + chargeTime;
            }
            visual.color = charging ? Color.Lerp(Color.white, new Color(1f, 0.65f, 0.2f), Mathf.PingPong(Time.time * 4f, 0.7f)) : Color.white;
            if (charging && Time.time >= nextShot)
            {
                Vector2 muzzle = (Vector2)transform.position + new Vector2(facing * 1.12f, 0.9f);
                var shot = Instantiate(projectilePrefab, muzzle, Quaternion.identity);
                Vector2 aim = (Vector2)player.transform.position - muzzle;
                if (aim.x * facing < 0.25f) aim.x = facing * 0.25f;
                shot.Launch(game, aim, training ? 4f : 6.5f, training ? 0 : 1, this, null);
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
        public void ResetEncounter() { charging = false; nextShot = Time.time + 1.5f; }
        public void OnDefeated() { visual.color = new Color(0.3f, 0.4f, 0.45f); }
    }
}
