using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class NeonVeilSceneryRevisionSetup
    {
        private const string Chapter1 = "Assets/Scenes/NeonVeilChapter1.unity";
        private const string Chapter2 = "Assets/Scenes/NeonVeilChapter2_Playable.unity";
        private const string Chapter3 = "Assets/Scenes/NeonVeilChapter3.unity";

        [MenuItem("NEON VEIL/Revision 2/Apply Scenery Revision To Current Chapter")]
        private static void ApplyMenu() { ApplyCurrentScene(); }

        // Mutates only the current scene; the caller owns review and saving.
        public static int ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before applying the scenery revision.");
            Scene scene = SceneManager.GetActiveScene();
            int changed;
            if (scene.path == Chapter1) changed = ApplyIndustrialContrastAndZoom(scene);
            else if (scene.path == Chapter2) changed = ApplyTransit(scene);
            else if (scene.path == Chapter3) changed = ApplyStaticCore(scene);
            else throw new InvalidOperationException("Open one of the three playable chapter scenes.");
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Scenery revision applied to " + scene.name + " (" + changed + " affected objects). Review before saving.");
            return changed;
        }

        private static int ApplyIndustrialContrastAndZoom(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            int changed = 0;
            foreach (var renderer in roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true)))
            {
                if (renderer.sprite == null) continue;
                string path = AssetDatabase.GetAssetPath(renderer.sprite);
                Color tint;
                if (path == "Assets/Sprites/Backgrounds/IndustrialWall_Cooled.png"
                    || path == "Assets/Sprites/Backgrounds/IndustrialWall.png")
                    tint = new Color(.72f, .79f, .85f, renderer.color.a);
                else if (path == "Assets/Sprites/Ground/IndustrialDeck_Cooled.png"
                    || path == "Assets/Sprites/Ground/IndustrialDeck.png")
                    tint = new Color(.98f, .99f, 1f, renderer.color.a);
                else continue;
                renderer.color = tint;
                EditorUtility.SetDirty(renderer);
                changed++;
            }
            var follow = roots.SelectMany(root => root.GetComponentsInChildren<FollowCamera2D>(true)).Single();
            var camera = follow.GetComponent<Camera>();
            if (camera == null) throw new InvalidOperationException("Chapter 1's gameplay camera is missing.");
            camera.orthographicSize = 6.5f;
            EditorUtility.SetDirty(camera);
            // Follow offset, minimum Y and damping retain their authored Chapter 1 composition.
            return changed + 1;
        }

        private static int ApplyTransit(Scene scene)
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(NeonVeilAmbientPolishSetup.FreightPath) == null)
                throw new InvalidOperationException("Import LoadedFreight.png as a single transparent sprite first.");
            int changed = 0;
            var roots = scene.GetRootGameObjects();
            // The old decorative bridges reused walkable silhouettes, but had no gameplay surface.
            // Remove that visual ambiguity; the replacement freight lines have loads, continuous rails and docks.
            foreach (var renderer in roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Where(renderer => renderer.name == "Suspended transit gantry"))
            {
                renderer.gameObject.SetActive(false);
                EditorUtility.SetDirty(renderer.gameObject);
                changed++;
            }
            // These elongated laser-texture particles were the loose ragged streaks in the skyline.
            foreach (var particles in roots.SelectMany(root => root.GetComponentsInChildren<ParticleSystem>(true))
                .Where(particles => particles.name == "Transit rain"))
            {
                particles.gameObject.SetActive(false);
                EditorUtility.SetDirty(particles.gameObject);
                changed++;
            }
            changed += NeonVeilAmbientPolishSetup.ApplyCurrentScene();
            // MovingTransitPlatform, FreightRideEncounter, colliders and gameplay hazards are untouched.
            return changed;
        }

        private static int ApplyStaticCore(Scene scene)
        {
            int changed = NeonVeilAmbientPolishSetup.ApplyCurrentScene();
            var roots = scene.GetRootGameObjects();
            var parallax = roots.SelectMany(root => root.GetComponentsInChildren<NeonParallax>(true))
                .SingleOrDefault(component => component.name == "Core Parallax");
            if (parallax != null)
            {
                var fields = new SerializedObject(parallax);
                var far = fields.FindProperty("farLayer").objectReferenceValue as Transform;
                if (far == null) throw new InvalidOperationException("The existing vault panorama layer is missing.");
                ExtendStaticVault(far);
                parallax.enabled = false;
                EditorUtility.SetDirty(parallax);
                changed++;
            }
            foreach (var particles in roots.SelectMany(root => root.GetComponentsInChildren<ParticleSystem>(true))
                .Where(particles => particles.name == "Core drifting motes"))
            {
                particles.gameObject.SetActive(false);
                EditorUtility.SetDirty(particles.gameObject);
                changed++;
            }
            // Attach removes old child renderers, so finish the hierarchy query before rebuilding any supports.
            var reactors = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Where(renderer => renderer != null && renderer.name == "Reactor beyond the haze").ToArray();
            foreach (var reactor in reactors)
            {
                if (reactor == null) continue;
                NeonVeilScenerySupports.Attach(reactor, true);
                changed++;
            }
            // CoreAtmosphere remains: it communicates the story reactor seal and live door states.
            // Bosses, portal waves, lasers, lifts and all other gameplay effects keep their existing behavior.
            return changed;
        }

        private static void ExtendStaticVault(Transform far)
        {
            var old = far.Find("Static vault coverage");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var template = far.GetComponentsInChildren<MeshFilter>(true)
                .FirstOrDefault(filter => filter.name.StartsWith("Core feathered panorama ", StringComparison.Ordinal));
            if (template == null || template.sharedMesh == null)
                throw new InvalidOperationException("The existing painted vault panorama mesh is missing.");
            var templateRenderer = template.GetComponent<MeshRenderer>();
            if (templateRenderer == null) throw new InvalidOperationException("The existing vault panorama renderer is missing.");
            var root = new GameObject("Static vault coverage").transform;
            root.SetParent(far, false);
            // The original seven panels end around x200 and relied on camera-following parallax.
            // Cover the full 650-unit route before freezing that layer.
            for (int i = 7; i <= 20; i++)
            {
                var panel = new GameObject("Static vault panel " + i, typeof(MeshFilter), typeof(MeshRenderer));
                panel.transform.SetParent(root, false);
                panel.transform.localPosition = new Vector3(-45 + i * 38, 8, 0);
                panel.transform.localRotation = template.transform.localRotation;
                panel.transform.localScale = template.transform.localScale;
                panel.GetComponent<MeshFilter>().sharedMesh = template.sharedMesh;
                var renderer = panel.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = templateRenderer.sharedMaterials;
                renderer.sortingLayerID = templateRenderer.sortingLayerID;
                renderer.sortingOrder = templateRenderer.sortingOrder;
            }
        }
    }
}
