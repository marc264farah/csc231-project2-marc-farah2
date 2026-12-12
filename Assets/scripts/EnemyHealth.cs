using System.Collections;
using UnityEngine;

namespace NeonVeil
{
    public class EnemyHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 3;
        [SerializeField] private SpriteRenderer bodySprite;
        [SerializeField] private Transform healthFill;
        [SerializeField, HideInInspector] private Vector3 authoredHealthFillScale;

        private int currentHealth;
        private Vector3 fullHealthScale;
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

        public Vector3 HudAnchor => bodySprite != null ? new Vector3(bodySprite.bounds.center.x,bodySprite.bounds.max.y+.38f,0) : transform.position+Vector3.up*2;
        public int CurrentHealth => currentHealth;
        public int MaximumHealth => maximumHealth;
        public bool IsDefeated => currentHealth <= 0;
        public bool SuppressDefeatFeedback { get; set; }
        public bool IsMajorBoss => IsBoss;
        internal void RestoreValue(int value)
        {
            currentHealth = Mathf.Clamp(value, 0, maximumHealth);
            if (healthFill != null)
            {
                var scale = fullHealthScale;
                scale.x *= (float)currentHealth / maximumHealth;
                healthFill.localScale = scale;
            }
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
            if (healthFill != null)
            {
                if (authoredHealthFillScale == Vector3.zero) authoredHealthFillScale = healthFill.localScale;
                fullHealthScale = authoredHealthFillScale;
            }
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
            if (IsBoss) chapter?.ScheduleSave();
            if (healthFill != null)
            {
                Vector3 scale = fullHealthScale;
                scale.x *= (float)currentHealth / maximumHealth;
                healthFill.localScale = scale;
            }

            if (IsDefeated)
            {
                chapter?.RecordEnemyDefeat(this);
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
                if (healthFill != null) healthFill.gameObject.SetActive(false);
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
            if (healthFill != null)
            {
                if (authoredHealthFillScale == Vector3.zero) authoredHealthFillScale = healthFill.localScale;
                fullHealthScale = authoredHealthFillScale;
                healthFill.localScale = fullHealthScale;
                healthFill.gameObject.SetActive(true);
            }
            var collider = GetComponent<Collider2D>();
            if (collider != null) collider.enabled = true;
            var body = GetComponent<Rigidbody2D>();
            if (body != null) { body.simulated = true; body.linearVelocity = Vector2.zero; body.angularVelocity = 0; }
        }

        public void RestoreHealth()
        {
            currentHealth = maximumHealth;
            if (bodySprite != null) bodySprite.color = Color.white;
            if (healthFill != null) healthFill.localScale = fullHealthScale;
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
