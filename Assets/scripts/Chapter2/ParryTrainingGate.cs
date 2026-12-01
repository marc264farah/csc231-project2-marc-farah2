using UnityEngine;

namespace NeonVeil
{
    public class ParryTrainingGate : MonoBehaviour
    {
        [SerializeField] private EnergyParry parry;
        [SerializeField] private Collider2D barrier;
        [SerializeField] private SpriteRenderer beam;
        [SerializeField] private TextMesh label;
        private void Update()
        {
            bool open = parry.Reflections > 0;
            barrier.enabled = !open;
            beam.enabled = !open;
            if (label != null) label.text = open ? "OVERRIDE ACCEPTED" : "PARRY TO OVERRIDE";
        }
    }
}
