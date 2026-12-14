using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NeonVeil
{
    // Menus were built for the mouse. When a gamepad is used and nothing is selected,
    // select the top-most visible button so the d-pad and stick can navigate.
    public sealed class GamepadMenuFocus : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<GamepadMenuFocus>() != null) return;
            var go = new GameObject("Gamepad menu focus");
            DontDestroyOnLoad(go);
            go.AddComponent<GamepadMenuFocus>();
        }

        private float nextScanAt;
        private ChapterGame game;

        private void Update()
        {
            var pad = Gamepad.current;
            var events = EventSystem.current;
            if (pad == null || events == null) return;
            // During play the face buttons are jump/attack: never let them press a HUD button.
            if (game == null) game = FindAnyObjectByType<ChapterGame>();
            if (game != null && (game.State == ChapterGame.GameState.Playing || game.State == ChapterGame.GameState.Dying ||
                                 game.State == ChapterGame.GameState.Cinematic))
            {
                if (events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);
                return;
            }
            if (Time.unscaledTime < nextScanAt) return;
            bool used = pad.dpad.ReadValue().sqrMagnitude > .25f || pad.leftStick.ReadValue().sqrMagnitude > .25f ||
                        pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            if (!used) return;
            var current = events.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy &&
                current.TryGetComponent<Selectable>(out var selected) && selected.IsInteractable()) return;
            nextScanAt = Time.unscaledTime + .2f;
            var first = FindObjectsByType<Button>()
                .Where(b => b.IsActive() && b.IsInteractable() && b.GetComponentInParent<Canvas>() != null)
                .OrderByDescending(b => b.transform.position.y).ThenBy(b => b.transform.position.x)
                .FirstOrDefault();
            if (first != null) events.SetSelectedGameObject(first.gameObject);
        }
    }
}
