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
        [SerializeField] private float patrolRange = 2f;
        [SerializeField] private float speed = 1.8f;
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
            else if (state == State.Windup) frame = Time.time - stateStarted < .3f ? 4 : 5;
            else if (state == State.Strike) frame = 6;
            else if (state == State.Recover) frame = 7;
            else if (Flies || Mathf.Abs(body.linearVelocity.x) > .05f) frame = (int)(Time.time * 7f) % 4;
            visual.sprite = frames[frame];
            visual.flipX = facing < 0;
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
                if (nearby) facing = difference.x >= 0 ? 1 : -1;
                if (nearby && (Flies || Mathf.Abs(difference.x) < 2.1f))
                { ChangeState(State.Windup, Flies ? 1f : kind == EnemyKind.CarapaceBrute ? .9f : .65f); return; }
                float next = body.position.x + facing * speed * Time.fixedDeltaTime;
                if (next > home.x + patrolRange || next < home.x - patrolRange) facing *= -1;
                bool supported = Flies || Physics2D.Raycast(body.position + new Vector2(facing * .9f, .4f), Vector2.down, 1.2f, 1);
                if (!supported) facing *= -1;
                Vector2 target = body.position + Vector2.right * facing * speed * Time.fixedDeltaTime;
                if (Flies) target.y = home.y + Mathf.Sin(Time.time * 2.4f + home.x) * .12f;
                body.MovePosition(target);
            }
            else if (Time.time >= until)
            {
                if (state == State.Windup)
                {
                    // Lock artwork, muzzle and hit direction together at the strike.
                    facing = difference.x >= 0 ? 1 : -1;
                    struck = false; ChangeState(State.Strike, .24f);
                }
                else if (state == State.Strike) ChangeState(State.Recover, Flies ? 1.5f : .8f);
                else ChangeState(State.Patrol, 0);
            }
            if (state != State.Strike || struck) return;
            struck = true;
            if (Flies)
            {
                Vector2 muzzle = body.position + new Vector2(facing * .8f, kind == EnemyKind.Interceptor ? .45f : 1.2f);
                Vector2 aim = (Vector2)player.transform.position - muzzle;
                if (aim.x * facing < .25f) aim.x = facing * .25f;
                var shot = Instantiate(projectile, muzzle, Quaternion.identity);
                shot.SetAppearance(shotFrames, kind == EnemyKind.SporeWeaver ? .7f : 1f, kind == EnemyKind.SporeWeaver ? .7f : .32f, kind == EnemyKind.SporeWeaver ? new Color(.65f, 1f, .3f) : new Color(1f, .7f, .25f));
                shot.LaunchFromEnemy(game, aim, kind == EnemyKind.SporeWeaver ? 4.8f : 6f, this);
                NeonAudio.Instance?.Play(NeonAudio.Cue.Shot);
            }
            else if (difference.x * facing >= -.1f && Mathf.Abs(difference.x) < 2.5f && Mathf.Abs(difference.y) < 2.2f)
            {
                player.TakeDamage(1, body.position + Vector2.right * facing);
                player.GetComponent<Subject09Presentation>()?.PlayImpact(player.transform.position);
            }
        }

        private void ChangeState(State next, float duration) { state = next; stateStarted = Time.time; until = Time.time + duration; }
        public void ReceiveReflection() { reflectedDamage = true; exposedUntil = Time.time + 3; health.TakeDamage(3); reflectedDamage = false; }
        public void ReceiveResonance()
        {
            if (reflectionOnly || health.IsDefeated) return;
            exposedUntil = Time.time + 3f; health.TakeDamage(2);
        }
        public void OnHit() { hurtUntil = Time.time + .18f; if (!health.IsDefeated) ChangeState(State.Recover, .65f); }
        public void OnDefeated() { body.linearVelocity = Vector2.zero; }
        public void ResetEncounter()
        {
            if (health.IsDefeated) return;
            body.position = home; transform.position = home; body.linearVelocity = Vector2.zero;
            exposedUntil = hurtUntil = 0; facing = 1; ChangeState(State.Patrol, 0);
        }
    }
}
