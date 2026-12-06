using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
    public class CampaignEnemy : MonoBehaviour
    {
        public enum EnemyKind { RailGuard, Interceptor, CarapaceBrute, SporeWeaver }
        private enum State { Patrol, Windup, Strike, Recover }
        [SerializeField] private EnemyKind kind;
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private SpriteRenderer energyIndicator;
        [SerializeField] private TransitProjectile projectile;
        [SerializeField] private Sprite[] shotFrames;
        [SerializeField] private bool reflectionOnly;
        [SerializeField] private bool requiresBladeFinisher;
        [SerializeField] private SpriteRenderer meleeArc;
        [SerializeField] private Sprite[] meleeFrames;
        [SerializeField] private float patrolRange = 2f;
        [SerializeField] private float speed = 1.8f;
        private readonly RaycastHit2D[] solidHits = new RaycastHit2D[8];
        private static ContactFilter2D SolidFilter => new ContactFilter2D { useLayerMask = true, layerMask = 1, useTriggers = false };
        private Rigidbody2D body;
        private EnemyHealth health;
        private Vector2 home;
        private State state;
        private int facing = 1;
        private float until;
        private float stateStarted;
        private float exposedUntil;
        private float hurtUntil;
        private bool struck;
        private bool reflectedDamage;
        public EnemyKind Kind => kind;
        public int Facing => facing;
        public Vector2 ReflectionTarget => (Vector2)transform.position + Vector2.up * (kind == EnemyKind.Interceptor ? .45f : .9f);
        public bool IsWindingUp => state == State.Windup;
        public bool RequiresBladeFinisher => requiresBladeFinisher;
        public float MeleeReach => kind == EnemyKind.RailGuard ? 2.5f : 2.8f;
        public bool BlocksNormalDamage => !reflectedDamage && (reflectionOnly || (kind == EnemyKind.CarapaceBrute && Time.time >= exposedUntil));
        private bool Flies => kind == EnemyKind.Interceptor || kind == EnemyKind.SporeWeaver;

        private void Awake() { body = GetComponent<Rigidbody2D>(); health = GetComponent<EnemyHealth>(); home = transform.position; }
        private void Start() { Physics2D.IgnoreCollision(GetComponent<Collider2D>(), player.GetComponent<Collider2D>()); ResetEncounter(); }

        private void Update()
        {
            if (frames == null || frames.Length < 12 || visual == null) return;
            int frame = 8 + (int)(Time.time * 2f) % 2;
            if (health.IsDefeated) frame = 11;
            else if (Time.time < hurtUntil) frame = 10;
            else if (state == State.Windup) frame = Time.time - stateStarted < (kind == EnemyKind.RailGuard ? .13f : .3f) ? 4 : 5;
            else if (state == State.Strike) frame = 6;
            else if (state == State.Recover) frame = 7;
            else if (Flies || Mathf.Abs(body.linearVelocity.x) > .05f) frame = (int)(Time.time * 7f) % 4;
            visual.sprite = frames[frame];
            visual.flipX = facing < 0;
            if (meleeArc != null) meleeArc.enabled = false;
            if (kind == EnemyKind.RailGuard)
            {
                float lunge = state == State.Strike && !health.IsDefeated ? Mathf.Sin(Mathf.Clamp01((Time.time - stateStarted) / .22f) * Mathf.PI) * .5f : 0;
                visual.transform.localPosition = Vector3.right * facing * lunge;
            }
            if (energyIndicator != null)
            {
                energyIndicator.enabled = !health.IsDefeated && (reflectionOnly || Time.time < exposedUntil);
                energyIndicator.transform.localPosition = new Vector3(kind == EnemyKind.CarapaceBrute ? facing * .18f : 0, kind == EnemyKind.CarapaceBrute ? 1.6f : .9f, 0);
                energyIndicator.color = reflectionOnly ? new Color(.8f, .3f, 1f, .4f + Mathf.Sin(Time.time * 5) * .1f) : new Color(.4f, 1f, 1f, .65f + Mathf.Sin(Time.time * 8) * .15f);
            }
        }

        private void FixedUpdate()
        {
            if (!game.CanPlay || health.IsDefeated) return;
            Vector2 difference = (Vector2)player.transform.position - body.position;
            body.linearVelocity = Vector2.zero;
            if (state == State.Patrol)
            {
                bool nearby = Mathf.Abs(difference.x) < (Flies ? 10f : 6f) && Mathf.Abs(difference.y) < 3.2f;
                if (nearby && Mathf.Abs(difference.x) > .25f) facing = difference.x > 0 ? 1 : -1;
                float attackRange = kind == EnemyKind.RailGuard ? 2.3f : 2.45f;
                if (nearby && (Flies || Mathf.Abs(difference.x) < attackRange))
                { ChangeState(State.Windup, Flies ? .65f : kind == EnemyKind.CarapaceBrute ? .6f : .26f); return; }
                // Chasing must not be reversed by the much smaller idle patrol boundary.
                if (!nearby)
                {
                    float next = body.position.x + facing * speed * Time.fixedDeltaTime;
                    if (next > home.x + patrolRange || next < home.x - patrolRange || !HasGroundAhead(facing)) facing *= -1;
                }
                if (!Flies && !HasGroundAhead(facing)) return;
                Vector2 target = body.position + Vector2.right * facing * speed * Time.fixedDeltaTime;
                if (Flies) target.y = home.y + Mathf.Sin(Time.time * 2.4f + home.x) * .12f;
                body.MovePosition(target);
            }
            else if (Time.time >= until)
            {
                if (state == State.Windup)
                {
                    // Lock artwork, muzzle and hit direction together at the strike.
                    if (Mathf.Abs(difference.x) > .25f) facing = difference.x > 0 ? 1 : -1;
                    struck = false; ChangeState(State.Strike, .22f);
                }
                else if (state == State.Strike) ChangeState(State.Recover, Flies ? .95f : kind == EnemyKind.RailGuard ? .32f : .55f);
                else ChangeState(State.Patrol, 0);
            }
            if (state != State.Strike || struck || Time.time - stateStarted < .06f) return;
            if (Flies)
            {
                struck = true;
                Vector2 muzzle = body.position + new Vector2(facing * .8f, kind == EnemyKind.Interceptor ? .45f : 1.2f);
                Vector2 aim = (Vector2)player.transform.position - muzzle;
                if (aim.x * facing < .25f) aim.x = facing * .25f;
                var shot = Instantiate(projectile, muzzle, Quaternion.identity);
                shot.SetAppearance(shotFrames, kind == EnemyKind.SporeWeaver ? .7f : 1f, kind == EnemyKind.SporeWeaver ? .7f : .32f, kind == EnemyKind.SporeWeaver ? new Color(.65f, 1f, .3f) : new Color(1f, .7f, .25f));
                shot.LaunchFromEnemy(game, aim, kind == EnemyKind.SporeWeaver ? 5.8f : 7.5f, this);
                NeonAudio.Instance?.Play(NeonAudio.Cue.Shot);
            }
            else if (MeleeBounds().Intersects(player.GetComponent<Collider2D>().bounds) && difference.x * facing > .1f)
            {
                Vector2 origin = body.position + Vector2.up * 1.25f;
                Vector2 contact = player.GetComponent<Collider2D>().ClosestPoint(origin);
                if (Physics2D.Linecast(origin, contact, SolidFilter, solidHits) > 0) return;
                // Resolve contact throughout the visible strike, once per target/attack.
                struck = true;
                player.TakeDamage(1, body.position + Vector2.right * facing);
                player.GetComponent<Subject09Presentation>()?.PlayImpact(player.transform.position);
            }
        }

        private bool HasGroundAhead(int direction) => Flies || Physics2D.Raycast(body.position + new Vector2(direction * .7f, .15f), Vector2.down, SolidFilter, solidHits, .65f) > 0;
        public Bounds MeleeBounds()
        {
            float reach = MeleeReach;
            if (kind == EnemyKind.RailGuard)
            {
                float artTip = facing > 0 ? visual.bounds.max.x - transform.position.x : transform.position.x - visual.bounds.min.x;
                reach = Mathf.Clamp(artTip - .18f, .5f, MeleeReach);
            }
            return new Bounds(transform.position + new Vector3(facing * reach * .5f, kind == EnemyKind.RailGuard ? 1.3f : .95f, 0), new Vector3(reach, kind == EnemyKind.RailGuard ? .8f : 1.8f, 1));
        }
        public bool AcceptsDamage(bool bladeStrike) => !BlocksNormalDamage && (!requiresBladeFinisher || health.CurrentHealth > 1 || bladeStrike);

        private void ChangeState(State next, float duration) { state = next; stateStarted = Time.time; until = Time.time + duration; }
        public void ReceiveReflection() { reflectedDamage = true; exposedUntil = Time.time + 3; health.TakeDamage(kind == EnemyKind.Interceptor ? 2 : 3); reflectedDamage = false; }
        public void ReceiveResonance()
        {
            if (reflectionOnly || health.IsDefeated) return;
            exposedUntil = Time.time + 3f;
            int damage = requiresBladeFinisher ? Mathf.Min(2, health.CurrentHealth - 1) : 2;
            if (damage > 0) health.TakeDamage(damage);
        }
        public void OnHit() { hurtUntil = Time.time + .16f; if (!health.IsDefeated) ChangeState(State.Recover, .45f); }
        public void OnDefeated() { body.linearVelocity = Vector2.zero; }
        public void ResetEncounter()
        {
            if (health.IsDefeated) return;
            body.position = home; transform.position = home; body.linearVelocity = Vector2.zero;
            exposedUntil = hurtUntil = 0; facing = 1; ChangeState(State.Patrol, 0);
        }
    }
}
