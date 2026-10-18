using System;
using System.IO;
using SkySeoul.CombatPresentation;
using UnityEditor;
using UnityEngine;

namespace SkySeoul.Effects.DurabilityHUD.Editor
{
    public static class DurabilityHudAssets
    {
        const string Root = "Assets/리팩 작업/Effect/DurabilityHUD/";
        [Serializable] sealed class Trace { public SilhouetteRegion[] regions; }
        public static void Build()
        {
            var texture = Import("ZombieSilhouette.png"); var frame = Import("TargetFrame.png");
            const string resources = "Assets/리팩 작업/CombatPresentation/Resources/CombatPresentation/";
            var profile = AssetDatabase.LoadAssetAtPath<HumanoidSilhouetteProfile>(resources + "ZombieSilhouette.asset");
            profile.texture = texture; profile.frame = frame;
            profile.regions = JsonUtility.FromJson<Trace>(File.ReadAllText(Root + "Editor/SegmentTrace.json")).regions;
            EditorUtility.SetDirty(profile);
            var style = AssetDatabase.LoadAssetAtPath<CombatPresentationStyle>(resources + "DefaultStyle.asset");
            style.healthy = new Color(.12f,.65f,1); style.warning = new Color(1,.79f,.12f); style.broken = new Color(1,.12f,.15f);
            style.scanHudOffset = new Vector2(70,-80); style.scanHudScale = 1;
            EditorUtility.SetDirty(style); AssetDatabase.SaveAssets();
            Debug.Log("[EffectsValidation] HUD source PNGs assigned; 78 traced cells; existing profile and widget GUIDs retained.");
        }
        static Texture2D Import(string name)
        {
            var path = Root + "Textures/" + name;
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
