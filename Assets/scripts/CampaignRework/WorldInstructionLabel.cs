using UnityEngine;
namespace NeonVeil
{
    public class WorldInstructionLabel : MonoBehaviour
    {
        [SerializeField] private TextMesh label;
        [SerializeField] private TextMesh shadow;
        private void LateUpdate()
        {
            shadow.text = label.text;
            shadow.GetComponent<MeshRenderer>().enabled = label.GetComponent<MeshRenderer>().enabled;
        }
    }
}
