using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonVeil
{
    [DefaultExecutionOrder(50)]
    public class Subject09Presentation : MonoBehaviour
    {
        // These values match the Pose parameter in the Subject 09 Animator Controller.
        public enum Pose { Idle, Run, Jump, Fall, Hurt, Death, Attack, Phase, Parry, AttackReturn, AttackFinish, Land, Roll, Drop }

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer armor;
        [SerializeField] private SpriteRenderer eye;
        [SerializeField] private Sprite effectSquare;
        [SerializeField] private Sprite bladeArc;
        [SerializeField] private Sprite landingArt;
        [SerializeField] private Sprite pickupArt;
        [SerializeField] private Sprite hitArt;

        [Header("Consistent body proportions")]
        [SerializeField] private float idleVisualScale = 1.26f;
        [SerializeField] private float runVisualScale = 1.22f;
        [SerializeField] private float airVisualScale = 1.5f;
        [SerializeField] private float hurtVisualScale = 1.5f;
        [SerializeField] private float attackVisualScale = 1.1f;
        [SerializeField] private float parryVisualScale = 1.1f;
        [SerializeField] private float matchedAirVisualScale = 1.22f;
        private static readonly float[] MatchedFallBoots = { 2f, 2.104294f, 2.116564f };
        private static readonly float[] MatchedAirBoots = { 2.1525f, 1.9125f, 1.0025f, 2.0425f, 2.0125f, 2.0125f, 2.0025f, 1.9625f };
        private readonly Dictionary<Sprite, float> bootOffsets = new Dictionary<Sprite, float>();
        private Pose renderedPose;


        private static readonly int PoseParameter = Animator.StringToHash("Pose");
        private static readonly Color HurtColor = new Color(1f, 0.23f, 0.33f);
        private static readonly Color PhaseColor = new Color(0.32f, 0.72f, 1f);
        private Color armorColor;
        private Color eyeColor;
        private Vector3 armorScale;
        private Vector3 armorPosition;
        private Pose movementPose;
        private float lastStride = -1f;
        public bool Running => movementPose == Pose.Run;
        private Pose actionPose;
        private bool jumpInProgress;
        private float jumpTakeoffHeight;
        private float lastGroundHeight;
        private float actionEnds;
        private float landStarted;
        private bool dead;
        private Coroutine phaseTrail;
        private GameObject activeBlade;
        private float attackStartedAt;
        private float attackDuration = .32f;
        public bool IsAttackAction => !dead && Time.time < actionEnds && actionPose == Pose.Attack;
        public bool IsParryAction => !dead && Time.time < actionEnds && actionPose == Pose.Parry;
        public bool IsHurtAction => !dead && Time.time < actionEnds && actionPose == Pose.Hurt;

        public void Setup(Animator playerAnimator, SpriteRenderer armorRenderer,
            SpriteRenderer eyeRenderer, Sprite square, Sprite arc = null)
        {
            animator = playerAnimator;
            armor = armorRenderer;
            eye = eyeRenderer;
            effectSquare = square;
            bladeArc = arc;
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (armor == null) armor = GetComponentInChildren<SpriteRenderer>();
            if (armor != null)
            {
                armorColor = armor.color;
                if (armorColor.a < 0.05f)
                {
                    armorColor = Color.white;
                    armor.color = armorColor;
                }
                armorScale = armor.transform.localScale;
                armorPosition = armor.transform.localPosition;
            }
            if (eye != null) eyeColor = eye.color;
        }

        public void BeginJump(float takeoffHeight)
        {
            jumpInProgress = true;
            jumpTakeoffHeight = takeoffHeight;
            // A new jump cuts a landing crouch or roll short.
            if (actionPose == Pose.Land || actionPose == Pose.Roll) actionEnds = 0f;
        }

        public void SetMovement(float horizontal, bool grounded, float height, float verticalSpeed, bool groundFarBelow, float intent, bool lethalFall = false)
        {
            // A direction change takes velocity through zero for a physics tick.
            bool moving = Mathf.Abs(horizontal) > .1f;
            if (moving && grounded) lastStride = Time.time;
            bool keepStride = Running && Time.time - lastStride < (Mathf.Abs(intent) > .01f ? .10f : .055f);
            Pose stride = moving || keepStride ? Pose.Run : Pose.Idle;
            if (grounded)
            {
                jumpInProgress = false;
                lastGroundHeight = height;
                movementPose = stride;
            }
            else
            {
                // Commit to a descent until contact. Passing over the next deck must
                // not bring back the standing/running pose while still in the air.
                // Coming back down from a jump stays in the descent pose until contact.
                // The panicked Fall only plays when no landing is reachable (a fall off
                // the map); every survivable drop uses the calm descending Drop frame.
                if (lethalFall || movementPose == Pose.Fall)
                {
                    jumpInProgress = false;
                    movementPose = Pose.Fall;
                    return;
                }
                if (jumpInProgress && verticalSpeed < -.25f && height < jumpTakeoffHeight + .25f)
                {
                    jumpInProgress = false;
                    movementPose = Pose.Drop;
                }
                if (jumpInProgress)
                    movementPose = Pose.Jump;
                else if (movementPose == Pose.Drop || (verticalSpeed < -.25f &&
                         (groundFarBelow || height < lastGroundHeight - .32f)))
                    movementPose = Pose.Drop;
                else
                    movementPose = stride;
            }
        }

        private void Update()
        {
            Pose pose = movementPose;
            // Landing is detected in the physics step, so for a frame or two the
            // movement pose can still read "falling". Only a fall that persists (rolling
            // off a ledge) or walking out of a standing crouch ends a landing here; a
            // new jump ends it in BeginJump.
            if (!dead && Time.time < actionEnds && (actionPose == Pose.Land || actionPose == Pose.Roll) &&
                Time.time > landStarted + .12f &&
                (movementPose == Pose.Jump || movementPose == Pose.Fall || movementPose == Pose.Drop ||
                 (actionPose == Pose.Land && movementPose == Pose.Run))) actionEnds = 0f;
            if (dead) pose = fellToDeath ? Pose.Fall : Pose.Death;
            else if (Time.time < actionEnds) pose = actionPose;

            renderedPose = pose;
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetInteger(PoseParameter, (int)pose);

            if (armor != null)
            {
                armor.color = armorColor;
                if (pose == Pose.Hurt) armor.color = Color.Lerp(armorColor, HurtColor, 0.72f);
                if (pose == Pose.Death) armor.color = Color.Lerp(armorColor, Color.black, 0.58f);
                if (pose == Pose.Phase) armor.color = Color.Lerp(armorColor, PhaseColor, 0.60f);
            }

            if (eye != null)
                eye.color = pose == Pose.Death ? Color.Lerp(eyeColor, Color.black, 0.88f) : eyeColor;
        }

        private void LateUpdate()
        {
            if (IsAttackAction && animator != null && animator.runtimeAnimatorController != null)
            {
                float progress = Mathf.Clamp01((Time.time - attackStartedAt) / Mathf.Max(.01f, attackDuration));
                animator.Play("Attack", 0, Mathf.Min(.999f, progress));
                animator.Update(0);
            }
            NormalizeBody(renderedPose);
            SpinRoll();
            TumbleFall();
        }

        // Landing roll (a high landing while running): he touches down in the Landing
        // crouch, tucks and rolls once along the deck, and comes up through the crouch
        // (the Roll clip swaps those frames). While the tucked frame turns about its
        // own middle it is lifted every tick so its lowest painted point stays on the
        // deck, neither sinking nor floating, and two faint afterimages trail the turn
        // so it reads as one quick tumble. The controller carries him forward meanwhile.
        // 13.5 u/s: a jump onto the same height (about 12) or a walk off a low ledge
        // lands normally; jumping down a deck or dropping 3+ units rolls.
        private const float RollDuration = .62f;
        private const float RollSpinStart = .08f, RollSpinEnd = .48f;
        private const float HighLandingSpeed = 13.5f;
        private const float TuckBottom = 1.0025f, GroundBottom = 2.1f;
        private const float RollTuckScale = .94f;
        private const string TuckFrame = "Subject09_AirHurtDeathMatched_2_IdleStyle";
        // The tucked frame's painted silhouette (convex outline and centre of mass, in
        // sprite units), measured from its alpha: the sprite mesh spans the whole cell.
        private static readonly Vector2 TuckCentre = new Vector2(-.01f, .58f);
        private static readonly Vector2[] TuckHull =
        {
            new Vector2(-1.44f, 0.75f), new Vector2(-1.28f, -0.85f), new Vector2(-1.24f, -0.97f), new Vector2(-1.15f, -0.99f),
            new Vector2(-0.16f, -0.87f), new Vector2(-0.05f, -0.82f), new Vector2(0.95f, 0.02f), new Vector2(1.46f, 0.83f),
            new Vector2(1.44f, 1.04f), new Vector2(1.08f, 1.72f), new Vector2(0.81f, 1.92f), new Vector2(0.60f, 1.94f),
            new Vector2(-0.86f, 1.47f), new Vector2(-1.05f, 1.31f), new Vector2(-1.41f, 0.85f)
        };
        private readonly SpriteRenderer[] rollGhosts = new SpriteRenderer[2];
        private readonly Dictionary<Sprite, Vector2> spriteCentres = new Dictionary<Sprite, Vector2>();
        private bool rolling;
        public bool IsRolling => !dead && Time.time < actionEnds && actionPose == Pose.Roll;

        private void SpinRoll()
        {
            if (armor == null) return;
            bool spinning = renderedPose == Pose.Roll && armor.sprite != null && armor.sprite.name == TuckFrame;
            if (!spinning)
            {
                if (rolling)
                {
                    rolling = false;
                    armor.transform.localRotation = Quaternion.identity;
                    lastBodySprite = null;
                    foreach (var ghost in rollGhosts) if (ghost != null) ghost.enabled = false;
                }
                return;
            }
            rolling = true;
            lastBodySprite = null; // let NormalizeBody place the frame afresh every tick
            float s = Mathf.Clamp01((Time.time - landStarted - RollSpinStart) / (RollSpinEnd - RollSpinStart));
            // Half linear, half eased: a steady tumble that settles into the crouch.
            float turn = -360f * (.5f * s + .5f * s * s * (3f - 2f * s));
            Transform t = armor.transform;
            Vector3 scale = t.localScale * RollTuckScale;
            // Where the deck is in the art's parent space: the unrotated tuck's bottom
            // lowered to the standing frames' boots.
            float ground = t.localPosition.y - (GroundBottom - TuckBottom) * armorScale.y - TuckBottom * t.localScale.y;
            Vector3 rest = t.localPosition;
            PlaceTucked(t, rest, scale, ground, turn, 0f);
            for (int i = 0; i < rollGhosts.Length; i++)
            {
                SpriteRenderer ghost = RollGhost(i);
                if (ghost == null) continue;
                float lag = 30f * (i + 1);
                bool show = s > 0f && s < 1f && Mathf.Abs(turn) > lag * .5f;
                ghost.enabled = show;
                if (!show) continue;
                ghost.sprite = armor.sprite;
                ghost.color = new Color(.62f, .82f, 1f, i == 0 ? .3f : .14f);
                PlaceTucked(ghost.transform, rest, scale, ground, turn + lag, -.14f * (i + 1));
            }
        }

        // Turns the tucked frame by `turn` degrees about its painted middle and rests its
        // lowest painted point on `ground`.
        private void PlaceTucked(Transform target, Vector3 rest, Vector3 scale, float ground, float turn, float behind)
        {
            Vector2 centre = TuckCentre;
            var spin = Quaternion.Euler(0f, 0f, turn);
            float lowest = float.PositiveInfinity;
            foreach (var v in TuckHull)
                lowest = Mathf.Min(lowest, (spin * Vector3.Scale(v - centre, scale)).y);
            Vector3 scaledCentre = Vector3.Scale(centre, scale);
            Vector3 hub = new Vector3(rest.x + scaledCentre.x + behind, ground - lowest, rest.z);
            target.localScale = scale;
            target.localRotation = spin;
            target.localPosition = hub - spin * scaledCentre;
        }

        private SpriteRenderer RollGhost(int index)
        {
            if (rollGhosts[index] != null) return rollGhosts[index];
            if (armor.transform.parent == null) return null;
            var ghost = new GameObject("Roll afterimage " + index, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            ghost.transform.SetParent(armor.transform.parent, false);
            ghost.sharedMaterial = armor.sharedMaterial;
            ghost.sortingLayerID = armor.sortingLayerID;
            ghost.sortingOrder = armor.sortingOrder - 1 - index;
            ghost.enabled = false;
            return rollGhosts[index] = ghost;
        }

        // The lethal fall tumbles: the flail tips slowly over backward as he drops and
        // darkens as he falls away into the pit.
        private float fallStarted = -1f;
        private void TumbleFall()
        {
            if (armor == null) return;
            if (renderedPose != Pose.Fall || armor.sprite == null)
            {
                if (fallStarted >= 0f)
                {
                    fallStarted = -1f;
                    armor.transform.localRotation = Quaternion.identity;
                    lastBodySprite = null;
                }
                return;
            }
            if (fallStarted < 0f) fallStarted = Time.time;
            lastBodySprite = null;
            float t = Time.time - fallStarted;
            float tilt = 40f * Mathf.SmoothStep(0f, 1f, t / .55f) + 6f * Mathf.Sin(t * 11f) * Mathf.Clamp01(t / .2f);
            if (!spriteCentres.TryGetValue(armor.sprite, out Vector2 centre))
            {
                Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
                foreach (var v in armor.sprite.vertices) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
                centre = (min + max) * .5f;
                spriteCentres[armor.sprite] = centre;
            }
            Transform art = armor.transform;
            var spin = Quaternion.Euler(0f, 0f, tilt);
            Vector3 scaledCentre = Vector3.Scale(centre, art.localScale);
            art.localRotation = spin;
            art.localPosition += scaledCentre - spin * scaledCentre;
            armor.color = Color.Lerp(armor.color, Color.black, .5f * Mathf.Clamp01((t - .1f) / .6f));
        }

        private Sprite lastBodySprite;
        private Pose lastBodyPose;
        private float lastParentY;
        private void NormalizeBody(Pose pose)
        {
            if (armor == null || armor.sprite == null) return;
            float parentY = armor.transform.parent != null ? armor.transform.parent.localPosition.y : 0f;
            if (lastBodySprite == armor.sprite && lastBodyPose == pose && lastParentY == parentY) return;
            lastBodySprite = armor.sprite;
            lastBodyPose = pose;
            lastParentY = parentY;
            if (armor.sprite.name.EndsWith("_IdleStyle", System.StringComparison.Ordinal))
            {
                // Keep the source gait/tuck/recoil/collapse, including airborne run
                // frames. Rescale around each frame's visible bottom, never a flat floor.
                string spriteName = armor.sprite.name;
                bool sprint = spriteName.StartsWith("Subject09_Sprint_", System.StringComparison.Ordinal);
                float scale = sprint ? 1f : matchedAirVisualScale;
                float bottom = 0f;
                if (!sprint && !bootOffsets.TryGetValue(armor.sprite, out bottom))
                {
                    string prefix = spriteName.StartsWith("Subject09_FallClear_", System.StringComparison.Ordinal)
                        ? "Subject09_FallClear_" : "Subject09_AirHurtDeathMatched_";
                    int length = spriteName.Length - prefix.Length - "_IdleStyle".Length;
                    if (length > 0 && int.TryParse(spriteName.Substring(prefix.Length, length), out int index))
                    {
                        var offsets = prefix == "Subject09_FallClear_" ? MatchedFallBoots : MatchedAirBoots;
                        if (index >= 0 && index < offsets.Length) bottom = offsets[index];
                    }
                    bootOffsets[armor.sprite] = bottom;
                }
                armor.transform.localScale = armorScale * scale;
                armor.transform.localPosition = armorPosition + Vector3.up * ((scale - 1f) * bottom * armorScale.y);
                return;
            }
            // The roll opens and closes in the Landing crouch frames.
            if (pose == Pose.Roll) pose = Pose.Land;
            if (pose == Pose.Run)
            {
                armor.transform.localScale = armorScale;
                armor.transform.localPosition = armorPosition;
                return;
            }
            float factor = pose == Pose.Idle || pose == Pose.Land ? idleVisualScale : pose == Pose.Run || pose == Pose.Phase ? runVisualScale :
                pose == Pose.Jump || pose == Pose.Fall || pose == Pose.Drop || pose == Pose.Death ? airVisualScale :
                pose == Pose.Hurt ? hurtVisualScale : pose == Pose.Parry ? parryVisualScale : attackVisualScale;
            armor.transform.localScale = armorScale * factor;
            float belowPivot;
            string name = armor.sprite.name;
            if (name.StartsWith("Subject09_SlashRebuilt_") && int.TryParse(name.Substring("Subject09_SlashRebuilt_".Length), out int frame))
                belowPivot = frame < 2 ? 2.64f : 2.23f;
            else if (!bootOffsets.TryGetValue(armor.sprite, out belowPivot))
            {
                float lowest = float.PositiveInfinity;
                foreach (var vertex in armor.sprite.vertices) lowest = Mathf.Min(lowest, vertex.y);
                belowPivot = -lowest;
                bootOffsets[armor.sprite] = belowPivot;
            }
            // Align feet to the accepted idle baseline without scaling to the sword's glow bounds.
            float height = pose == Pose.Idle || pose == Pose.Land ? .06f + (idleVisualScale - 1.16f) * armorScale.y * 1.85f :
                .06f + (belowPivot * factor - 2.1624f) * armorScale.y;
            if (pose == Pose.Hurt || pose == Pose.Death || pose == Pose.Parry)
            {
                // These painted poses have transparent padding below their boots/body.
                // Anchor the visible pixels, including Death's intermediate Fall frame.
                float visibleBottom = name == "Subject09_SideStrikePreserved" ? 2.24f : belowPivot;
                height = visibleBottom * factor * armorScale.y - .9f - armorPosition.y;
            }
            if (armor.transform.parent != null) height -= armor.transform.parent.localPosition.y;
            armor.transform.localPosition = armorPosition + Vector3.up * height;
        }

        public void PlayParryImpact(Vector2 position, bool perfect)
        {
            Burst(position, new Color(.3f, .95f, 1f));
            if (!perfect || pickupArt == null) return;
            var ring = CreateEffect("Perfect parry flash", pickupArt);
            ring.transform.position = position;
            ring.transform.localScale = Vector3.one * .46f;
            StartCoroutine(FadeEffect(ring, new Color(.4f, 1f, 1f, .95f), .28f, Vector2.up * .12f));
        }
        public void PlayHurt()
        {
            if (dead) return;
            ShowAction(Pose.Hurt, 0.29f);
            Burst(transform.position, HurtColor);
        }

        // A fall off the map keeps flailing as he drops out of view; every other
        // death plays the collapse.
        private bool fellToDeath;

        public void CancelAction()
        {
            if (dead || actionPose == Pose.Phase) return;
            actionEnds = 0f;
        }

        public void PlayDeath(bool fell = false)
        {
            if (dead) return;
            dead = true;
            fellToDeath = fell;
            if (!fell) Burst(transform.position, HurtColor);
        }

        public void PlayAttack(int comboIndex = 0, float duration = .32f)
        {
            if (dead) return;
            attackStartedAt = Time.time;
            attackDuration = duration;
            ShowAction(Pose.Attack, duration);
            // The Attack clip now contains the complete blade swing and energy trail.
            if (animator != null && animator.runtimeAnimatorController != null) return;
            Sprite sprite = bladeArc != null ? bladeArc : effectSquare;
            if (sprite == null) return;

            if (activeBlade != null) Destroy(activeBlade);
            SpriteRenderer arc = CreateEffect("Energy Blade Arc", sprite);
            activeBlade = arc.gameObject;
            StartCoroutine(AnimateArc(arc));
        }

        public void PlayParry() { if (!dead) ShowAction(Pose.Parry, 0.24f); }

        public void PlayPhase()
        {
            if (dead) return;
            ShowAction(Pose.Phase, 0.22f);
            NeonPostFX.Phase();
            if (phaseTrail != null) StopCoroutine(phaseTrail);
            phaseTrail = StartCoroutine(LeavePhaseTrail());
        }

        public void PlayImpact(Vector2 position)
        {
            Burst(position, new Color(1f, 0.75f, 0.30f));
        }

        public void PlayLanding(Vector2 position, float strength = 1f, bool moving = false, float fallSpeed = 0f)
        {
            Sprite sprite = landingArt != null ? landingArt : effectSquare;
            if (sprite == null) return;
            SpriteRenderer burst = CreateEffect("Painted Landing Burst", sprite);
            burst.transform.position = position + Vector2.down * .79f;
            burst.transform.localScale = landingArt != null
                ? new Vector3(0.28f, 0.17f, 1f) : new Vector3(0.5f, 0.12f, 1f);
            burst.transform.localScale *= Mathf.Lerp(.55f, 1f, strength);
            StartCoroutine(FadeEffect(burst, new Color(1f, 1f, 1f, Mathf.Lerp(.4f,.88f,strength)),
                0.19f, Vector2.zero));
            // Never interrupt another action (attack, hurt, parry).
            if (dead || Time.time < actionEnds) return;
            landStarted = Time.time;
            if (moving)
            {
                // Only a high landing (a drop of about 3.5 units or more, i.e. more than a
                // full jump on flat ground) is absorbed with a roll; ordinary jumps and
                // small drops keep the stride.
                if (fallSpeed >= HighLandingSpeed) ShowAction(Pose.Roll, RollDuration);
            }
            else if (strength > .15f)
            {
                // Standing landing: absorb the drop in a crouch and rise with the full
                // Landing sequence; bigger drops stay down a little longer.
                ShowAction(Pose.Land, Mathf.Lerp(.3f, .44f, strength));
            }
        }
        public void PlayPickup(Vector2 position)
        {
            Sprite sprite = pickupArt != null ? pickupArt : effectSquare;
            if (sprite == null) return;
            SpriteRenderer burst = CreateEffect("Painted Pickup Burst", sprite);
            burst.transform.position = position;
            burst.transform.localScale = Vector3.one * (pickupArt != null ? 0.36f : 0.4f);
            StartCoroutine(FadeEffect(burst, new Color(1f, 1f, 1f, 0.94f),
                0.42f, Vector2.up * 0.5f));
        }
        public void ResetPresentation()
        {
            dead = false;
            fellToDeath = false;
            actionEnds = 0f;
            jumpInProgress = false;
            lastGroundHeight = transform.position.y;
            lastStride = -1f;
            movementPose = Pose.Idle;
            if (activeBlade != null) Destroy(activeBlade);
            if (phaseTrail != null)
            {
                StopCoroutine(phaseTrail);
                phaseTrail = null;
            }
            if (armor != null) armor.color = armorColor;
            if (eye != null) eye.color = eyeColor;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetInteger(PoseParameter, (int)Pose.Idle);
                animator.Play(nameof(Pose.Idle), 0, 0f);
            }
        }

        private void ShowAction(Pose pose, float duration)
        {
            actionPose = pose;
            actionEnds = Time.time + duration;
        }

        private IEnumerator AnimateArc(SpriteRenderer arc)
        {
            float facing = animator != null && animator.transform.lossyScale.x < 0f ? -1f : 1f;
            float size = arc.sprite.bounds.size.x;
            float duration = 0.23f;
            Destroy(arc.gameObject, duration);
            for (float time = 0f; time < duration && arc != null; time += Time.deltaTime)
            {
                float progress = time / duration;
                arc.transform.position = transform.position + new Vector3(facing * 0.66f, 0.18f, 0f);
                arc.transform.rotation = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(31f, -30f, progress));
                arc.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 2.3f, progress) / size;
                arc.flipX = facing < 0f;
                arc.color = new Color(0.32f, 0.96f, 1f, Mathf.Sin(progress * 2.7f + 0.4f));
                yield return null;
            }
        }

        private IEnumerator LeavePhaseTrail()
        {
            if (armor == null || armor.sprite == null) yield break;
            for (int i = 0; i < 5; i++)
            {
                SpriteRenderer ghost = CreateEffect("Phase Afterimage", armor.sprite);
                ghost.sortingOrder = armor.sortingOrder - 1;
                ghost.transform.SetPositionAndRotation(armor.transform.position, armor.transform.rotation);
                ghost.transform.localScale = armor.transform.lossyScale;
                Color color = new Color(0.24f, 0.69f, 1f, 0.58f);
                StartCoroutine(FadeEffect(ghost, color, 0.20f, Vector2.zero));
                yield return new WaitForSeconds(0.033f);
            }
            phaseTrail = null;
        }

        private void Burst(Vector2 position, Color color)
        {
            Sprite sprite = hitArt != null ? hitArt : effectSquare;
            if (sprite == null) return;
            SpriteRenderer burst = CreateEffect("Painted Hit Burst", sprite);
            burst.transform.position = position;
            burst.transform.localScale = Vector3.one * (hitArt != null ? 0.34f : 0.5f);
            Color tint = hitArt != null ? Color.Lerp(Color.white, color, 0.15f) : color;
            tint.a = 0.93f;
            StartCoroutine(FadeEffect(burst, tint, 0.19f, Vector2.zero));
        }
        private SpriteRenderer CreateEffect(string effectName, Sprite sprite)
        {
            SpriteRenderer effect = new GameObject(effectName).AddComponent<SpriteRenderer>();
            effect.sprite = sprite;
            if (armor != null)
            {
                effect.sortingLayerID = armor.sortingLayerID;
                effect.sortingOrder = armor.sortingOrder + 8;
            }
            return effect;
        }

        private static IEnumerator FadeEffect(SpriteRenderer effect, Color color, float duration, Vector2 velocity)
        {
            Destroy(effect.gameObject, duration);
            float opacity = color.a;
            for (float time = 0f; time < duration && effect != null; time += Time.deltaTime)
            {
                effect.transform.position += (Vector3)velocity * Time.deltaTime;
                color.a = opacity * (1f - time / duration);
                effect.color = color;
                yield return null;
            }
        }
    }
}
