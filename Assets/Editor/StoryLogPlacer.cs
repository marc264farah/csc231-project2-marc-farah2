using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonVeil.EditorTools
{
    // Places three DataLog terminals in each chapter, just past checkpoints 1–3,
    // on the first walkable ground found by a downward raycast. Re-running the
    // tool replaces the previous placement.
    public static class StoryLogPlacer
    {
        private const string SpritePath = "Assets/Sprites/UI/DataLogTerminal.png";
        private static readonly string[] Scenes =
        {
            "Assets/Scenes/NeonVeilChapter1.unity",
            "Assets/Scenes/NeonVeilChapter2_Playable.unity",
            "Assets/Scenes/NeonVeilChapter3.unity"
        };
        private static readonly float[] Offsets = { 8f, 6f, 10f, 4f, 12f, 3f, 14f };

        [MenuItem("Neon Veil/Place Story Logs")]
        public static void PlaceAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Leave Play Mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sprite = TerminalSprite();
            for (int chapter = 0; chapter < Scenes.Length; chapter++)
            {
                var scene = EditorSceneManager.OpenScene(Scenes[chapter], OpenSceneMode.Single);
                foreach (var old in Object.FindObjectsByType<DataLog>(FindObjectsInactive.Include))
                    Object.DestroyImmediate(old.gameObject);
                var player = Object.FindAnyObjectByType<Subject09Controller>();
                int mask = player != null ? new SerializedObject(player).FindProperty("groundLayers").intValue : 1;
                var checkpoints = Object.FindObjectsByType<ChapterMarker>()
                    .Select(m => new SerializedObject(m))
                    .Where(s => s.FindProperty("kind").enumValueIndex == (int)ChapterMarker.MarkerKind.Checkpoint)
                    .Select(s => (number: s.FindProperty("number").intValue,
                                  spawn: (s.FindProperty("spawnPoint").objectReferenceValue as Transform)?.position
                                         ?? ((Component)s.targetObject).transform.position))
                    .Where(c => c.number >= 1 && c.number <= StoryLogs.PerChapter)
                    .OrderBy(c => c.number).ToArray();
                var root = new GameObject("Story logs").transform;
                int placed = 0;
                foreach (var checkpoint in checkpoints)
                {
                    int id = chapter * StoryLogs.PerChapter + checkpoint.number - 1;
                    if (!TryFindGround(checkpoint.spawn, mask, out Vector2 ground))
                    {
                        Debug.LogWarning($"No ground near checkpoint {checkpoint.number} in {scene.name}; log {id} skipped.");
                        continue;
                    }
                    Build(root, id, ground, sprite);
                    placed++;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"{scene.name}: placed {placed} story logs.");
            }
            EditorSceneManager.OpenScene(Scenes[0]);
        }

        private static bool TryFindGround(Vector3 spawn, int mask, out Vector2 point)
        {
            foreach (float offset in Offsets)
            {
                var origin = new Vector2(spawn.x + offset, spawn.y + 2.5f);
                if (Physics2D.OverlapPoint(origin, mask) != null) continue;
                var hit = Physics2D.Raycast(origin, Vector2.down, 9f, mask);
                if (hit.collider == null || hit.normal.y < .7f) continue;
                if (Physics2D.OverlapBox(hit.point + Vector2.up * .8f, new Vector2(.8f, 1.2f), 0f, mask) != null) continue;
                point = hit.point;
                return true;
            }
            point = default;
            return false;
        }

        private static void Build(Transform parent, int id, Vector2 ground, Sprite sprite)
        {
            var go = new GameObject($"Data log {id + 1:00}");
            go.transform.SetParent(parent, false);
            go.transform.position = ground + Vector2.up * .75f;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.1f, 1.5f);
            var visual = new GameObject("Terminal").AddComponent<SpriteRenderer>();
            visual.transform.SetParent(go.transform, false);
            visual.sprite = sprite;
            visual.sortingOrder = 40;
            var log = go.AddComponent<DataLog>();
            var so = new SerializedObject(log);
            so.FindProperty("logId").intValue = id;
            so.FindProperty("visual").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A small amber data terminal, drawn once and saved as a sprite asset.
        private static Sprite TerminalSprite()
        {
            if (!File.Exists(SpritePath))
            {
                const int w = 40, h = 48;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var clear = new Color(0, 0, 0, 0);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = clear;
                    bool body = x >= 4 && x < w - 4 && y >= 10 && y < h - 2;
                    bool stand = x >= 16 && x < 24 && y >= 2 && y < 10 || (y < 4 && x >= 10 && x < 30);
                    if (body || stand) c = new Color(.09f, .11f, .14f, 1f);
                    if (body && (x == 4 || x == w - 5 || y == 10 || y == h - 3)) c = new Color(1f, .66f, .24f, 1f);
                    bool screen = x >= 8 && x < w - 8 && y >= 14 && y < h - 6;
                    if (screen) c = (y % 4 == 0 && x < w - 12 - (y * 7 % 9)) ? new Color(1f, .9f, .62f, 1f) : new Color(.55f, .3f, .08f, 1f);
                    tex.SetPixel(x, y, c);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 40;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }
    }
}
