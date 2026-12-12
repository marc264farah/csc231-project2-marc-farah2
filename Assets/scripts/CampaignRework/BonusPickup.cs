using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class BonusPickup : MonoBehaviour
    {
        public enum BonusKind { Repair, PhaseCoolant, SpeedBoost }
        [SerializeField] private ChapterGame game;
        [SerializeField] private BonusKind kind;
        [SerializeField] private Transform visual;
        [SerializeField] private int repairAmount = 1;
        private Vector3 restPosition;
        private bool collected;
        public BonusKind Kind => kind;
        public bool IsCollected => collected;

        private void Awake() { if (visual != null) restPosition = visual.localPosition; }
        private void Update()
        {
            if (game == null || !game.CanPlay || visual == null) return;
            visual.localPosition = restPosition + Vector3.up * Mathf.Sin(Time.time * 3f + transform.position.x) * .085f;
        }
        private void OnTriggerEnter2D(Collider2D other) { TryCollect(other.GetComponent<Subject09Controller>()); }
        private void OnTriggerStay2D(Collider2D other) { TryCollect(other.GetComponent<Subject09Controller>()); }

        public bool TryCollect(Subject09Controller player)
        {
            if (collected || game == null || !game.CanPlay || player == null || player.IsDead) return false;
            string message;
            switch (kind)
            {
                case BonusKind.Repair:
                    if (!player.RestoreHealth(repairAmount)) return false;
                    message = "REPAIR   +" + repairAmount + " HP";
                    break;
                case BonusKind.PhaseCoolant:
                    var combat = player.GetComponent<Subject09Combat>();
                    if (combat == null || combat.PhaseRemaining <= .01f) return false;
                    combat.RefreshPhaseCooldown();
                    message = "PHASE COOLANT\nDash ready again.";
                    break;
                case BonusKind.SpeedBoost:
                    if (!player.ApplySpeedBoost()) return false;
                    message = "SPEED   +25%   /   4s";
                    break;
                default: return false;
            }
            collected = true;
            game.ScheduleSave();
            NeonAudio.Instance?.Play(NeonAudio.Cue.Collect);
            player.GetComponent<Subject09Presentation>()?.PlayPickup(transform.position);
            game.PickupNotice(message);
            // A bonus is used once per chapter attempt and does not affect energy-cell objectives.
            gameObject.SetActive(false);
            return true;
        }
    }
}
