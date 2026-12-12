using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonVeil
{
    // SideSwordSlash chooses the action material at order 100. Grade only the costume-edit atlases afterwards.
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class PlayerPaletteMatch : MonoBehaviour
    {
        private SpriteRenderer armor;
        private Material previousMaterial;
        private MaterialPropertyBlock properties;
        private static Material sprint, air, fall;
        private static bool loaded;
        private static readonly int HeadRect = Shader.PropertyToID("_PaletteHeadRect");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false; sprint = air = fall = null;
            SceneManager.sceneLoaded -= AttachScene;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= AttachScene;
            SceneManager.sceneLoaded += AttachScene;
            AttachPlayers();
        }

        private static void AttachScene(Scene scene, LoadSceneMode mode) { AttachPlayers(); }

        public static void AttachPlayers()
        {
            foreach (var player in UnityEngine.Object.FindObjectsByType<Subject09Presentation>(FindObjectsInactive.Include))
                if (player.GetComponent<PlayerPaletteMatch>() == null) player.gameObject.AddComponent<PlayerPaletteMatch>();
        }

        private void Awake()
        {
            properties = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
                if (renderer.name == "Subject 09 animated art") { armor = renderer; break; }
            if (armor != null) previousMaterial = armor.sharedMaterial;
            if (!loaded)
            {
                sprint = Resources.Load<Material>("NeonVeil/PlayerPaletteSprint");
                air = Resources.Load<Material>("NeonVeil/PlayerPaletteAir");
                fall = Resources.Load<Material>("NeonVeil/PlayerPaletteFall");
                loaded = true;
            }
        }

        private void LateUpdate()
        {
            if (armor == null || armor.sprite == null) return;
            string name = armor.sprite.name;
            Material material = null;
            string sheet = null;
            int index = -1;
            if (name.EndsWith("_IdleStyle", StringComparison.Ordinal))
            {
                if (TryFrame(name,"Subject09_Sprint_",out index)) { material = sprint; sheet = "SprintIdleMatched"; }
                else if (TryFrame(name,"Subject09_AirHurtDeathMatched_",out index)) { material = air; sheet = "AirHurtDeathIdleMatched"; }
                else if (TryFrame(name,"Subject09_FallClear_",out index)) { material = fall; sheet = "FallIdleMatched"; }
            }
            if (material == null)
            {
                if (IsPaletteMaterial(armor.sharedMaterial)) armor.sharedMaterial = previousMaterial;
                return;
            }
            if (!IsPaletteMaterial(armor.sharedMaterial)) previousMaterial = armor.sharedMaterial;
            armor.sharedMaterial = material;
            Rect pixels = HeadPixels(sheet,index);
            float width = armor.sprite.texture.width, height = armor.sprite.texture.height;
            armor.GetPropertyBlock(properties);
            properties.SetVector(HeadRect,new Vector4(pixels.xMin/width,(height-pixels.yMax)/height,pixels.xMax/width,(height-pixels.yMin)/height));
            armor.SetPropertyBlock(properties);
        }

        private void OnDisable()
        {
            if (armor != null && IsPaletteMaterial(armor.sharedMaterial)) armor.sharedMaterial = previousMaterial;
        }

        private static bool IsPaletteMaterial(Material value) { return value != null && (value == sprint || value == air || value == fall); }

        private static bool TryFrame(string name,string prefix,out int index)
        {
            index = -1;
            return name.StartsWith(prefix,StringComparison.Ordinal) && int.TryParse(name.Substring(prefix.Length,name.Length-prefix.Length-"_IdleStyle".Length),out index);
        }

        // Top-left source pixel coordinates; this protects facial skin, hair, visor and collar lighting.
        // These regions affect only RGB masks and never change a sprite, pivot, pose or transform.
        public static Rect HeadPixels(string sheet,int index)
        {
            Rect[] regions;
            switch (sheet)
            {
                case "IdleAttackMatched":
                    regions = new[] { new Rect(260,0,140,125),new Rect(895,0,140,125),new Rect(260,625,140,125),new Rect(895,625,140,125) }; break;
                case "SprintIdleMatched":
                    regions = new[] { new Rect(280,20,125,130),new Rect(725,20,130,130),new Rect(1160,10,135,135),new Rect(1600,20,145,130),
                        new Rect(280,470,130,135),new Rect(730,470,130,135),new Rect(1160,470,140,135),new Rect(1605,470,140,135) }; break;
                case "AirHurtDeathIdleMatched":
                    regions = new[] { new Rect(260,140,115,120),new Rect(690,65,115,125),new Rect(1120,15,125,125),new Rect(1570,80,125,130),
                        new Rect(105,475,125,130),new Rect(665,525,125,130),new Rect(1160,640,120,135),new Rect(1630,760,135,115) }; break;
                case "FallIdleMatched":
                    regions = new[] { new Rect(275,0,155,150),new Rect(940,10,165,160),new Rect(1725,30,165,165) }; break;
                default: return new Rect();
            }
            return index >= 0 && index < regions.Length ? regions[index] : new Rect();
        }
    }
}
