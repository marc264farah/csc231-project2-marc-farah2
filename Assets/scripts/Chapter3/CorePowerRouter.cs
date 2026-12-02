using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonVeil
{
    public class CorePowerRouter : MonoBehaviour
    {
        [SerializeField] private ChapterGame game;
        [SerializeField] private Subject09Controller player;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private CorePowerRelay[] relays;
        [SerializeField] private CoreEscape escape;
        private InputAction interact;
        private CorePowerRelay previousRelay;
        private bool wasAtCore;
        public int RelayCount => relays.Length;
        public int RoutedCount
        {
            get
            {
                int count = 0;
                foreach (var relay in relays) if (relay.IsRouted) count++;
                return count;
            }
        }
        public bool AllRouted => RoutedCount == RelayCount;

        private void Awake() { interact = inputActions.FindAction("Player/Interact", true); }
        private void OnEnable() { interact?.Enable(); }
        private void OnDisable() { interact?.Disable(); }

        private void Update()
        {
            if (!game.CanPlay || player.IsDead) return;
            bool atCore = escape.IsNearConsole;
            if (atCore && !wasAtCore && !escape.IsSealed)
                game.ShowObjectiveHint(AllRouted ? "CORE READY\nPress E to seal the core and begin evacuation." : "CORE OFFLINE\nRoute all three relays before sealing the core.");
            wasAtCore = atCore;
            var nearest = FindNearestRelay();
            if (nearest != previousRelay && nearest != null && !escape.IsSealed)
                game.ShowObjectiveHint($"RELAY {nearest.Number:00}  /  E TO ROUTE POWER\nTravel power opens the door, powers the lift, and disables its containment laser.");
            previousRelay = nearest;
            if (!interact.WasPressedThisFrame()) return;
            if (atCore) { escape.TrySeal(); return; }
            if (nearest == null) return;
            if (escape.IsSealed) { game.ShowObjectiveHint("EVACUATION ACTIVE\nRelay settings are locked. Reach the exit."); return; }
            nearest.SetRouted(!nearest.IsRouted);
            NeonAudio.Instance?.Play(NeonAudio.Cue.Parry);
            game.ShowObjectiveHint(nearest.IsRouted ? "TRAVEL POWER ROUTED\nDoor open. Lift powered. Containment beam disabled." : "CONTAINMENT POWER RESTORED\nDoor closed. Lift stopped. Watch the containment beam.");
        }

        private CorePowerRelay FindNearestRelay()
        {
            CorePowerRelay nearest = null;
            float distance = 2.4f;
            foreach (var relay in relays)
            {
                float next = Vector2.Distance(player.transform.position, relay.transform.position + Vector3.up * 0.8f);
                if (next < distance) { nearest = relay; distance = next; }
            }
            return nearest;
        }
    }
}
