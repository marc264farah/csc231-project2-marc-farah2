using UnityEngine;
namespace NeonVeil
{
    public class WorldInstructionLabel : MonoBehaviour
    {
        [SerializeField] private TextMesh label;
        [SerializeField] private TextMesh shadow;
        private MeshRenderer foreground, backdrop;

        private void Awake()
        {
            foreground = label.GetComponent<MeshRenderer>();
            backdrop = shadow.GetComponent<MeshRenderer>();
        }

        private void LateUpdate()
        {
            if (shadow.text != label.text) shadow.text = label.text;
            if (backdrop.enabled != foreground.enabled) backdrop.enabled = foreground.enabled;
        }
    }
}
