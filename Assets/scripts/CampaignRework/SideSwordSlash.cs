using UnityEngine;
namespace NeonVeil
{
    public class SideSwordSlash : MonoBehaviour
    {
        [SerializeField] private Subject09Controller player;
        [SerializeField] private Subject09Combat combat;
        [SerializeField] private SpriteRenderer blade;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private SpriteRenderer armor;
        [SerializeField] private Material preservedArmorMaterial;
        private Material originalMaterial;
        private void Awake() { originalMaterial = armor.sharedMaterial; }
        private bool previousAttack;
        private float started;
        private void LateUpdate()
        {
            if (armor != null && armor.sprite != null)
            {
                bool paintedAttack = combat.IsAttacking && !player.IsPhasing && (armor.sprite.name.StartsWith("Subject09_SlashRebuilt") || armor.sprite.name == "Subject09_SideStrikePreserved");
                armor.sharedMaterial = paintedAttack ? preservedArmorMaterial : originalMaterial;
            }
            bool attack = combat.IsAttacking && !player.IsDead && !player.IsPhasing;
            if (attack && !previousAttack) started = Time.time;
            previousAttack = attack;
            float time = Time.time - started;
            blade.enabled = attack && time >= .07f && time < .28f;
            if (!blade.enabled || frames.Length == 0) return;
            blade.sprite = frames[Mathf.Clamp((int)((time - .07f) / .0625f), 0, frames.Length - 1)];
            blade.transform.position = player.transform.position + new Vector3(player.Facing * .7f, .5f, 0);
            blade.transform.rotation = Quaternion.identity;
            blade.transform.localScale = new Vector3(player.Facing * 2.7f / blade.sprite.bounds.size.x, .7f / blade.sprite.bounds.size.y, 1);
        }
    }
}
