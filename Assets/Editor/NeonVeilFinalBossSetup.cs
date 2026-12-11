using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonVeil.Editor
{
    public static partial class NeonVeilChapterBuilder
    {
        [MenuItem("NEON VEIL/Project 3/Add Veilheart Final Boss")]
        public static void AddVeilheartFinalBoss()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != Chapter3Path)
                throw new InvalidOperationException("Open Chapter 3 outside Play Mode.");
            var game = Object.FindAnyObjectByType<ChapterGame>();
            var player = Object.FindAnyObjectByType<Subject09Controller>();
            var core = Object.FindAnyObjectByType<CoreEscape>();
            var ui = Object.FindAnyObjectByType<ChapterUI>();
            var root = ReworkGroup("Veilheart final encounter");
            var actor = ReworkGroup("Veilheart Sovereign", root); actor.position = new Vector2(638, 0); actor.gameObject.layer = 2;
            var body = actor.GetComponent<Rigidbody2D>(); if (body == null) body = actor.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            var collider = actor.GetComponent<BoxCollider2D>(); if (collider == null) collider = actor.gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(2.3f, 3.7f); collider.offset = new Vector2(0, 1.85f);
            var poses = ReworkFrames("VeilheartSovereign");
            if (poses.Length != 6) throw new InvalidOperationException("Import the six Veilheart boss poses first.");
            float scale = 4.1f / poses[0].bounds.size.y;
            var visual = ReworkVisual(actor, "Sovereign carapace", poses[0], Vector2.zero, poses[0].bounds.size * scale, 10);
            visual.color = Color.white; visual.flipX = true;
            var health = actor.GetComponent<EnemyHealth>(); if (health == null) health = actor.gameObject.AddComponent<EnemyHealth>();
            Set(health, "bodySprite", visual, "maximumHealth", 12);
            var boss = actor.GetComponent<VeilheartBoss>(); if (boss == null) boss = actor.gameObject.AddComponent<VeilheartBoss>();
            var entry = root.Find("Veilheart arena entry");
            if (entry == null) entry = TransitBarrier(root, "Veilheart arena entry", 628, 0, AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath));
            entry.GetComponent<Collider2D>().enabled = false; entry.GetComponentInChildren<SpriteRenderer>().enabled = false;
            var effects = ReworkFrames("CampaignEffects");
            var rupture = ReworkVisual(root, "Veilheart ground rupture", effects[12], new Vector2(632, .12f), new Vector2(2.5f, .45f), 12);
            rupture.enabled = false;
            var resonance = player.GetComponent<ResonanceBreak>();
            var ringMaterial = (Material)new SerializedObject(resonance).FindProperty("ringMaterial").objectReferenceValue;
            rupture.sharedMaterial = ringMaterial;
            var halo = ReworkVisual(actor, "Sovereign reactor halo", effects[12], Vector2.up * 2.1f, new Vector2(3.5f, 3.5f), 9);
            halo.sharedMaterial = ringMaterial;
            Set(boss, "game", game, "player", player, "core", core, "visual", visual, "heartHalo", halo,
                "projectile", AssetDatabase.LoadAssetAtPath<TransitProjectile>(ProjectilePath), "ruptureArt", rupture,
                "entryBarrier", entry.GetComponent<Collider2D>(), "entryBeam", entry.GetComponentInChildren<SpriteRenderer>());
            CampaignSceneSetup.ArrayReferences(boss, "frames", poses);
            var transformed = ReworkFrames("VeilheartSovereignPhase2");
            if (transformed.Length != 6) throw new InvalidOperationException("Import the six transformed boss poses first.");
            CampaignSceneSetup.ArrayReferences(boss, "phaseTwoFrames", transformed);
            var bossData = new SerializedObject(boss);
            bossData.FindProperty("phaseTwoScale").vector3Value = Vector3.one * (4.1f / transformed[0].bounds.size.y);
            bossData.ApplyModifiedPropertiesWithoutUndo();
            CampaignSceneSetup.ArrayReferences(boss, "shotFrames", effects.Skip(8).Take(4).ToArray());
            CampaignSceneSetup.ArrayReferences(boss, "ruptureFrames", effects.Skip(12).Take(4).ToArray());
            Set(core, "finalBoss", boss);
            var finalLock = (ResonanceSeal)new SerializedObject(core).FindProperty("finalSeal").objectReferenceValue;
            Set(finalLock, "hideWhenBroken", true);
            var exit = (Collider2D)new SerializedObject(core).FindProperty("exitBarrier").objectReferenceValue;
            exit.transform.position = new Vector2(648, 0);
            var extraction = Object.FindObjectsByType<ChapterMarker>().Single(m => new SerializedObject(m).FindProperty("kind").enumValueIndex == 2);
            extraction.transform.position = new Vector2(650, 1.55f);
            var hud = ui.transform.Find("HUD");
            var art = hud.Find("Health panel").GetComponent<Image>();
            var card = hud.Find("Veilheart boss status") as RectTransform;
            if (card == null) card = CampaignSceneSetup.Card(hud, "Veilheart boss status", art, new Vector2(650, 70));
            card.anchorMin = card.anchorMax = new Vector2(.5f, 1); card.pivot = new Vector2(.5f, 1); card.anchoredPosition = new Vector2(0, -178);
            var label = card.GetComponentInChildren<Text>();
            if (label == null)
            {
                var text = new GameObject("Boss status", typeof(RectTransform)).transform; text.SetParent(card, false);
                var rect = (RectTransform)text; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(18, 6); rect.offsetMax = new Vector2(-18, -6);
                label = text.gameObject.AddComponent<Text>(); label.font = ui.GetComponentInChildren<Text>(true).font;
            }
            label.fontSize = 18; label.alignment = TextAnchor.MiddleCenter; label.color = new Color(.65f, 1f, 1f); label.supportRichText = false;
            label.text = "VEILHEART SOVEREIGN  12/12\nPARRY, RESONANCE BREAK, THEN SWORD STRIKES";
            Set(ui, "bossPanel", card.gameObject, "bossLabel", label); card.gameObject.SetActive(false);
            var responsive = ui.GetComponent<ResponsiveInterface>();
            var headers = new SerializedObject(responsive).FindProperty("headerPanels");
            var panels = Enumerable.Range(0, headers.arraySize).Select(i => headers.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
            if (!panels.Contains(card)) panels.Add(card);
            CampaignSceneSetup.ArrayReferences(responsive, "headerPanels", panels.ToArray());
            // Introduce the combination before the arena seals behind the player.
            Tutorial2(root, game, ui, 623, 0, "VEILHEART AHEAD\nParry its cyan shot, release Resonance Break near the cracked shield, then slash its exposed core. Jump the ground marks.");
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
    }
}
