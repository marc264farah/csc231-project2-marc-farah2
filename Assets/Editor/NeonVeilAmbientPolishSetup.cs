using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static class NeonVeilAmbientPolishSetup
    {
        public const string RootName = "District ambient machinery";
        public const string FreightPath = "Assets/Sprites/Chapter2/LoadedFreight.png";
        private static readonly Color TransitTone = new Color(.46f, .55f, .61f, 1f);

        [MenuItem("NEON VEIL/Project 3/Apply Background Machinery")]
        public static void ApplyBackgroundMachinery() { ApplyCurrentScene(); }

        public static int ApplyCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before applying background machinery.");
            Scene scene = SceneManager.GetActiveScene();
            bool transit = scene.path == "Assets/Scenes/NeonVeilChapter2_Playable.unity";
            bool core = scene.path == "Assets/Scenes/NeonVeilChapter3.unity";
            if (!transit && !core) throw new InvalidOperationException("Open playable Chapter 2 or Chapter 3.");
            var roots = scene.GetRootGameObjects();
            // Chapter 3 intentionally has no added machinery, animated reactors or hanging widgets.
            if (core)
            {
                foreach (var old in roots.Where(o => o.name == RootName)) Object.DestroyImmediate(old);
                EditorSceneManager.MarkSceneDirty(scene);
                return 0;
            }
            Sprite freight = AssetDatabase.LoadAssetAtPath<Sprite>(FreightPath);
            if (freight == null) throw new InvalidOperationException("Import LoadedFreight.png as one transparent sprite before applying transit scenery.");
            var game = roots.SelectMany(o => o.GetComponentsInChildren<ChapterGame>(true)).Single();
            var player = roots.SelectMany(o => o.GetComponentsInChildren<Subject09Controller>(true)).Single();
            var camera = roots.SelectMany(o => o.GetComponentsInChildren<Camera>(true)).First();
            Sprite post = NeonVeilScenerySupports.PostSprite();
            foreach (var old in roots.Where(o => o.name == RootName)) Object.DestroyImmediate(old);
            Transform root = Group(RootName, null, Vector2.zero);
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            var items = new List<DistrictAmbientMotion.MotionItem>();
            BuildTransit(root, items, freight, post);
            var motion = root.gameObject.AddComponent<DistrictAmbientMotion>();
            motion.Configure(game, player, camera.transform, null, items.ToArray());
            EditorUtility.SetDirty(motion);
            EditorSceneManager.MarkSceneDirty(scene);
            return items.Count;
        }

        private static void BuildTransit(Transform root, List<DistrictAmbientMotion.MotionItem> items,
            Sprite freight, Sprite post)
        {
            float[] centers = { 122f, 306f, 492f };
            float[] heights = { 7.85f, 7.65f, 8.8f };
            for (int i = 0; i < centers.Length; i++)
            {
                float halfRoute = i == 2 ? 37f : 42f;
                Vector2 start = new Vector2(centers[i] - halfRoute, heights[i]);
                Vector2 end = new Vector2(centers[i] + halfRoute, heights[i]);
                var line = Group("Rear freight line " + (i + 1), root, Vector2.zero);
                float railY = heights[i] - .53f;
                float roofY = heights[i] + 2.25f;
                Color steel = new Color(.36f, .44f, .49f, 1);
                // Continuous painted steel ties the loading masts, carrier wheels and roof together.
                NeonVeilScenerySupports.MetalSpan(line, "Freight running rail", post,
                    new Vector2(start.x - 4, railY), new Vector2(end.x + 4, railY), .20f, steel, -29);
                NeonVeilScenerySupports.MetalSpan(line, "Freight lower rail", post,
                    new Vector2(start.x - 4, railY - .25f), new Vector2(end.x + 4, railY - .25f), .12f, steel, -29);
                NeonVeilScenerySupports.MetalSpan(line, "Freight roof girder", post,
                    new Vector2(start.x - 4.5f, roofY), new Vector2(end.x + 4.5f, roofY), .30f, steel, -30);
                for (int station = 0; station < 9; station++)
                {
                    float x = Mathf.Lerp(start.x - 3.9f, end.x + 3.9f, station / 8f);
                    // Continue past the highest camera position, including jumps on rising lifts.
                    NeonVeilScenerySupports.MetalSpan(line, "Overhead hanger", post,
                        new Vector2(x, roofY - .14f), new Vector2(x, 23f), .24f, steel, -31);
                    NeonVeilScenerySupports.MetalSpan(line, "Suspension clamp", post,
                        new Vector2(x, roofY - .26f), new Vector2(x, roofY + .26f), .5f, steel, -28);
                    foreach (int side in new[]{-1,1})
                    {
                        if ((station == 0 && side < 0) || (station == 8 && side > 0)) continue;
                        NeonVeilScenerySupports.MetalSpan(line, "Diagonal brace", post,
                            new Vector2(x, roofY - .92f), new Vector2(x + side * 1.15f, roofY), .16f, steel, -31);
                    }
                    NeonVeilScenerySupports.MetalSpan(line, station == 0 || station == 8 ? "Loading dock mast" : "Rail suspension",
                        post, new Vector2(x, railY - .3f), new Vector2(x, roofY + .12f),
                        station == 0 || station == 8 ? .38f : .22f, steel, -30);
                    NeonVeilScenerySupports.MetalSpan(line, "Bolted rail collar", post,
                        new Vector2(x, railY - .18f), new Vector2(x, railY + .18f), .46f, steel, -28);
                }
                var carrier = Group("Loaded freight carrier " + (i + 1), line,
                    Vector2.Lerp(start, end, .18f + i * .26f));
                var visual = carrier.gameObject.AddComponent<SpriteRenderer>();
                visual.sprite = freight;
                visual.color = TransitTone;
                visual.sortingOrder = -27;
                float scale = 1.2f / freight.bounds.size.y;
                carrier.localScale = Vector3.one * scale;
                // The target itself is the painted carrier: its complete renderer bounds drive safe wraps.
                carrier.localPosition -= freight.bounds.center * scale;
                items.Add(new DistrictAmbientMotion.MotionItem {
                    target = carrier, visual = visual, kind = DistrictAmbientMotion.MotionKind.Freight,
                    continuousFreight = true, routeStart = start - (Vector2)(freight.bounds.center * scale),
                    routeEnd = end - (Vector2)(freight.bounds.center * scale),
                    routeSpeed = 1.8f + i * .14f, offscreenMargin = 2.5f,
                    phase = .18f + i * .26f, travel = i % 2 == 0 ? Vector2.right : Vector2.left,
                    parallax = 0, visibilityDistance = 0
                });
            }
        }

        private static Transform Group(string name, Transform parent, Vector2 position)
        {
            var obj = new GameObject(name).transform;
            obj.SetParent(parent, false);
            obj.localPosition = position;
            return obj;
        }
    }
}
