using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(Subject09Controller), typeof(Rigidbody2D))]
    public class ArmoredFootsteps : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField, Min(.1f)] private float strideDistance = 2.6f;
        private Subject09Controller player;
        private Subject09Presentation presentation;
        private Rigidbody2D body;
        private float distance;
        private bool rightFoot;

        private void Awake()
        {
            player = GetComponent<Subject09Controller>();
            presentation = GetComponent<Subject09Presentation>();
            body = GetComponent<Rigidbody2D>();
        }

        private void LateUpdate()
        {
            float speed = Mathf.Abs(body.linearVelocity.x);
            if (!game.CanPlay || player.IsDead || !player.IsGrounded || player.IsPhasing ||
                (speed < 1f && (presentation == null || !presentation.Running)) || (presentation != null && presentation.IsHurtAction))
            {
                distance = 0;
                return;
            }
            distance += speed * Time.deltaTime;
            if (distance < strideDistance) return;
            distance %= strideDistance;
            NeonAudio.Instance?.Play(rightFoot ? NeonAudio.Cue.FootstepRight : NeonAudio.Cue.FootstepLeft);
            rightFoot = !rightFoot;
        }
    }
}
