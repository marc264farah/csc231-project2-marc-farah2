using System.Collections;
using UnityEngine;

namespace NeonVeil
{
    public class EnemyHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 3;
        [SerializeField] private SpriteRenderer bodySprite;
        [SerializeField] private Transform healthFill;
        private int currentHealth;
        private SpriteRenderer gauge;
        private EnemyGaugeArt gaugeArt;
        private bool organicGauge;
        private Color normalColor;
        private Coroutine hitFlash;
        private Coroutine defeatRoutine;
        private ChapterEnemy enemy;
        private RailwardenBoss boss;
        private VeilheartBoss coreBoss;
        private TransitTurret turret;
        private CampaignEnemy campaignEnemy;
        private CombatFeedback feedback;
        private ChapterGame chapter;

        public Vector3 HudAnchor => gauge != null ? gauge.transform.position + Vector3.up * .46f :
            bodySprite != null ? new Vector3(bodySprite.bounds.center.x,bodySprite.bounds.max.y+.38f,0) : transform.position+Vector3.up*2;
        public int CurrentHealth => currentHealth;
        public int MaximumHealth => maximumHealth;
        public bool IsDefeated => currentHealth <= 0;
        public bool SuppressDefeatFeedback { get; set; }
        public bool IsMajorBoss => IsBoss;
        internal void RestoreValue(int value)
        {
            currentHealth = Mathf.Clamp(value, 0, maximumHealth);
            RefreshGauge();
            if (IsDefeated && TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
        }

        private bool IsBoss => boss != null || coreBoss != null;

        private void Awake()
        {
            enemy = GetComponent<ChapterEnemy>();
            boss = GetComponent<RailwardenBoss>();
            coreBoss = GetComponent<VeilheartBoss>();
            turret = GetComponent<TransitTurret>();
            campaignEnemy = GetComponent<CampaignEnemy>();
            feedback = GetComponent<CombatFeedback>();
            chapter = FindAnyObjectByType<ChapterGame>();
            if (feedback == null) feedback = gameObject.AddComponent<CombatFeedback>();
            currentHealth = maximumHealth;
            if (bodySprite != null) normalColor = bodySprite.color;
            // Retire both parts of the old plain bar, including the empty tray on death.
            if (healthFill != null) healthFill.gameObject.SetActive(false);
            var tray = transform.Find("Health tray");
            if (tray != null) tray.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (IsBoss || chapter == null || (turret != null && turret.IsTraining)) return;
            if (!chapter.TryGetComponent(out gaugeArt)) gaugeArt = chapter.gameObject.AddComponent<EnemyGaugeArt>();
            // A portal clone can already contain the template's gauge child.
            var child = transform.Find("Armor gauge");
            gauge = child != null ? child.GetComponent<SpriteRenderer>() : new GameObject("Armor gauge").AddComponent<SpriteRenderer>();
            gauge.transform.SetParent(transform, false);
            if (bodySprite != null) gauge.sortingLayerID = bodySprite.sortingLayerID;
            gauge.sortingOrder = 24;
            organicGauge = feedback != null && feedback.UsesAlienTheme(bodySprite);
            float top = TryGetComponent<Collider2D>(out var hitbox) ? hitbox.bounds.max.y : transform.position.y + 1f;
            if (bodySprite != null && bodySprite.enabled) top = Mathf.Max(top, bodySprite.bounds.max.y);
            Vector3 origin = transform.position;
            // The original district socket sits between the silhouette and the attack cue.
            gauge.transform.position = enemy != null && healthFill != null
                ? healthFill.position : new Vector3(origin.x, top + .24f, origin.z);
            if (enemy != null) enemy.AttachWarning(gaugeArt, gauge.transform.position);
            Vector3 scale = transform.lossyScale;
            gauge.transform.localScale = new Vector3(1f / Mathf.Abs(scale.x), 1f / Mathf.Abs(scale.y), 1);
            RefreshGauge();
        }

        private void RefreshGauge()
        {
            if (gauge == null) return;
            gauge.enabled = !IsDefeated;
            if (gauge.enabled) gauge.sprite = gaugeArt.Get(currentHealth, maximumHealth, organicGauge);
        }

        public void TakeDamage(int damage, bool bladeStrike = false)
        {
            if (IsDefeated || damage <= 0) return;
            bool rejected = (coreBoss != null && !coreBoss.TryAcceptHit(bladeStrike))
                || (boss != null && !boss.TryAcceptHit(bladeStrike))
                || (turret != null && turret.BlocksNormalDamage)
                || (campaignEnemy != null && !campaignEnemy.AcceptsDamage(bladeStrike, damage));
            if (rejected)
            {
                if (bladeStrike) { feedback?.PlayBlocked(bodySprite); chapter?.ShowTarget(this,true); }
                return;
            }
            currentHealth = Mathf.Max(0, currentHealth - damage);
            if (IsBoss) { chapter?.ScheduleSave(); FollowCamera2D.Shake(.1f, .15f); }
            RefreshGauge();

            if (IsDefeated)
            {
                chapter?.RecordEnemyDefeat(this);
                if (IsBoss) { chapter?.SlowMotion(.3f, .9f); FollowCamera2D.Shake(.45f, .7f); }
                if (hitFlash != null) { StopCoroutine(hitFlash); hitFlash = null; }
                enemy?.OnDefeated();
                boss?.OnDefeated();
                coreBoss?.OnDefeated();
                turret?.OnDefeated();
                campaignEnemy?.OnDefeated();
                var collider = GetComponent<Collider2D>();
                if (collider != null) collider.enabled = false;
                var body = GetComponent<Rigidbody2D>();
                if (body != null) body.simulated = false;
                if (!IsBoss && !SuppressDefeatFeedback) feedback?.PlayDefeat(bodySprite);
                defeatRoutine = StartCoroutine(Defeat());
                return;
            }

            chapter?.ShowTarget(this,false);
            enemy?.OnHit();
            boss?.OnHit();
            coreBoss?.OnHit();
            campaignEnemy?.OnHit();
            if (bodySprite == null) return;
            if (hitFlash != null) StopCoroutine(hitFlash);
            hitFlash = StartCoroutine(FlashOnHit());
        }

        // Called immediately after cloning a boss minion. Ordinary enemies keep their authored health.
        public void ConfigureSummon(int hitPoints)
        {
            if (hitFlash != null) { StopCoroutine(hitFlash); hitFlash = null; }
            if (defeatRoutine != null) { StopCoroutine(defeatRoutine); defeatRoutine = null; }
            maximumHealth = currentHealth = Mathf.Max(1, hitPoints);
            SuppressDefeatFeedback = false;
            if (feedback == null) feedback = GetComponent<CombatFeedback>();
            feedback?.SuppressDefeatEffects(false);
            if (bodySprite != null)
            {
                bodySprite.enabled = true;
                normalColor = Color.white;
                bodySprite.color = normalColor;
            }
            RefreshGauge();
            var collider = GetComponent<Collider2D>();
            if (collider != null) collider.enabled = true;
            var body = GetComponent<Rigidbody2D>();
            if (body != null) { body.simulated = true; body.linearVelocity = Vector2.zero; body.angularVelocity = 0; }
        }

        public void RestoreHealth()
        {
            currentHealth = maximumHealth;
            if (bodySprite != null) bodySprite.color = Color.white;
            RefreshGauge();
        }

        private IEnumerator Defeat()
        {
            if (IsBoss)
            {
                // Bosses own their corpse, transformation and ending effects.
                if (bodySprite != null) bodySprite.color = Color.white;
                yield return new WaitForSeconds(.32f);
            }
            else
            {
                var color = bodySprite != null ? bodySprite.color : Color.white;
                bool alien = feedback != null && feedback.UsesAlienTheme(bodySprite);
                for (float time = 0; time < .32f; time += Time.deltaTime)
                {
                    if (bodySprite != null)
                    {
                        var tint = Color.Lerp(color, alien ? new Color(.55f, .3f, .7f) : new Color(.35f, .4f, .45f), time / .32f);
                        tint.a = color.a * (1 - time / .32f);
                        bodySprite.color = tint;
                    }
                    yield return null;
                }
                if (bodySprite != null) { var tint = bodySprite.color; tint.a = 0; bodySprite.color = tint; }
                gameObject.SetActive(false);
            }
            defeatRoutine = null;
        }

        private IEnumerator FlashOnHit()
        {
            bodySprite.color = Color.white;
            yield return new WaitForSeconds(.13f);
            bodySprite.color = normalColor;
            hitFlash = null;
        }
    }
}
