using UnityEngine;

namespace NeonVeil
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class ChapterTutorial : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private ChapterUI ui;
        [SerializeField, TextArea] private string message;
        private float showAgainAt;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!game.CanPlay || Time.time < showAgainAt || other.GetComponent<Subject09Controller>() == null) return;
            ui.ShowHint(message);
            showAgainAt = Time.time + 8f;
        }
    }
}
