using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonVeil.Editor
{
    public static class NeonVeilPlayerPaletteSetup
    {
        private const string Folder = "Assets/Resources/NeonVeil";
        private const string ShaderName = "NEON VEIL/Player Palette";
        private sealed class Samples
        {
            public Vector3 armor;
            public Vector3 cloth;
            public int armorCount, clothCount;
        }

        [MenuItem("NEON VEIL/Project 3/Match Player Materials to Idle")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before calibrating palette materials.");
            var shader = Shader.Find(ShaderName);
            if (shader == null) throw new InvalidOperationException("The player palette shader has not imported.");
            // Read decoded PNG bytes, never change source PNGs, importer flags, slices, clips or scenes.
            var target = Measure("IdleAttackMatched");
            string[] sheets = { "SprintIdleMatched", "AirHurtDeathIdleMatched", "FallIdleMatched" };
            string[] names = { "Sprint", "Air", "Fall" };
            var measured = new Samples[sheets.Length];
            for (int i=0;i<sheets.Length;i++) measured[i] = Measure(sheets[i]);
            EnsureFolder("Assets","Resources"); EnsureFolder("Assets/Resources","NeonVeil");
            for (int i=0;i<sheets.Length;i++)
            {
                string path = Folder + "/PlayerPalette" + names[i] + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material,path); }
                material.shader = shader;
                material.SetColor("_Color",Color.white);
                material.SetVector("_PaletteSource",new Vector4(measured[i].armor.x,measured[i].armor.y,measured[i].armor.z,1));
                material.SetVector("_PaletteTarget",new Vector4(target.armor.x,target.armor.y,target.armor.z,1));
                material.SetVector("_ClothTint",new Vector4(Ratio(target.cloth.x,measured[i].cloth.x),Ratio(target.cloth.y,measured[i].cloth.y),Ratio(target.cloth.z,measured[i].cloth.z),1));
                material.SetVector("_NeutralRange",new Vector4(.035f,.14f,0,0));
                EditorUtility.SetDirty(material);
                Debug.Log("Player palette " + names[i] + " armor sRGB q15/50/85 " + Format(measured[i].armor) + " -> " + Format(target.armor)
                    + "; cloth RGB " + Format(measured[i].cloth*255) + " -> " + Format(target.cloth*255)
                    + "; samples " + measured[i].armorCount + "/" + measured[i].clothCount + ". Head/skin and blue glow protected.");
            }
            AssetDatabase.SaveAssets();
            Validate();
        }

        public static void Validate()
        {
            foreach (string name in new[] { "Sprint", "Air", "Fall" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/PlayerPalette" + name + ".mat");
                if (material == null || material.shader == null || material.shader.name != ShaderName)
                    throw new InvalidOperationException("Missing calibrated player material: " + name);
                foreach (string property in new[] { "_PaletteSource", "_PaletteTarget" })
                {
                    Vector4 value = material.GetVector(property);
                    if (!(value.x > 0 && value.x < value.y && value.y < value.z && value.z < 1))
                        throw new InvalidOperationException("Palette tone curve must be monotone: " + name + "/" + property);
                }
            }
            Debug.Log("Player palette material validation passed. PNGs, animation curves, sprite pivots and action materials were not changed.");
        }

        private static Samples Measure(string sheet)
        {
            string path = "Assets/Sprites/Characters/Subject09_" + sheet + ".png";
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false,false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path),false)) throw new InvalidOperationException("Cannot decode palette reference: " + path);
                var pixels = texture.GetPixels32();
                var armor = new List<float>(); var red = new List<float>(); var green = new List<float>(); var blue = new List<float>();
                int frames = sheet == "IdleAttackMatched" ? 4 : sheet == "FallIdleMatched" ? 3 : 8;
                var heads = new Rect[frames];
                for (int i=0;i<frames;i++) heads[i] = PlayerPaletteMatch.HeadPixels(sheet,i);
                for (int i=0;i<pixels.Length;i++)
                {
                    Color32 color = pixels[i]; if (color.a < 240) continue;
                    float x = i%texture.width, y = texture.height-1-i/texture.width;
                    bool head = false;
                    foreach (var region in heads) if (region.Contains(new Vector2(x,y))) { head = true; break; }
                    if (head) continue;
                    float r=color.r/255f,g=color.g/255f,b=color.b/255f;
                    float maximum=Mathf.Max(r,Mathf.Max(g,b)),minimum=Mathf.Min(r,Mathf.Min(g,b));
                    float luminance=.2126f*r+.7152f*g+.0722f*b;
                    if (maximum-minimum < .085f && luminance > .04f && luminance < .90f) armor.Add(luminance);
                    if (r-g > .07f && b-g > .02f && r-b < .20f && r < .8f && luminance > .06f)
                    { red.Add(r); green.Add(g); blue.Add(b); }
                }
                if (armor.Count < 1000 || red.Count < 100) throw new InvalidOperationException("Insufficient neutral armor/cloth samples: " + sheet);
                armor.Sort(); red.Sort(); green.Sort(); blue.Sort();
                return new Samples { armor=new Vector3(Quantile(armor,.15f),Quantile(armor,.5f),Quantile(armor,.85f)),
                    cloth=new Vector3(Quantile(red,.5f),Quantile(green,.5f),Quantile(blue,.5f)),armorCount=armor.Count,clothCount=red.Count };
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
        private static float Quantile(List<float> values,float quantile) { return values[Mathf.FloorToInt((values.Count-1)*quantile)]; }
        private static float Ratio(float target,float source) { return Mathf.Clamp(target/Mathf.Max(.0001f,source),.65f,1.25f); }
        private static string Format(Vector3 value) { return value.x.ToString("F4",CultureInfo.InvariantCulture)+"/"+value.y.ToString("F4",CultureInfo.InvariantCulture)+"/"+value.z.ToString("F4",CultureInfo.InvariantCulture); }
        private static void EnsureFolder(string parent,string name) { if (!AssetDatabase.IsValidFolder(parent+"/"+name)) AssetDatabase.CreateFolder(parent,name); }
    }
}
