using System;
using System.Collections.Generic;
using System.IO;
using Battle;
using Character;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using BodyPart = Battle.BodyPart;

namespace SkySeoul.Effects.BodyDamage.Editor
{
    public static class BodyDamageAssets
    {
        const string Root = "Assets/리팩 작업/Effect/BodyDamage/";
        public static void Build()
        {
            Directory.CreateDirectory(Root + "Materials"); Directory.CreateDirectory(Root + "Meshes");
            Directory.CreateDirectory("tmp/effects-review/original");
            const string path = "Assets/리팩 작업/Test/Zombie.prefab";
            if (!File.Exists("tmp/effects-review/original/Zombie.prefab")) File.Copy(path,"tmp/effects-review/original/Zombie.prefab");
            AssetDatabase.Refresh();
            var baker = Material("Baker", "SkySeoul/Effects/Damage Baker");
            var surface = Material("Surface", "SkySeoul/Effects/Body Damage Surface");
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var combat = root.GetComponent<CharacterCombatComponent>();
                if (combat == null) throw new Exception("Zombie root combat not found");
                var presenter = root.GetComponent<BodyDamagePresenter>();
                if (presenter == null) presenter = root.AddComponent<BodyDamagePresenter>();
                presenter.combat = combat;
                var animator = root.GetComponentInChildren<Animator>();
                if (animator == null || !animator.isHuman) throw new Exception("Need explicit body-part anchors for non-humanoid model");
                var renderers = new List<ManagedSkinGoreRenderer>();
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (skin.sharedMesh == null) continue;
                    var managed = skin.GetComponent<ManagedSkinGoreRenderer>();
                    if (managed == null) managed = skin.gameObject.AddComponent<ManagedSkinGoreRenderer>();
                    managed.skin = skin; managed.goreMaterial = surface; managed.bakerMaterial = baker; managed.goreMapResolution = 256;
                    string meshPath = Root + "Meshes/" + skin.sharedMesh.name.Replace('/','_') + "_DamageUV.asset";
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if (mesh == null)
                    {
                        mesh = Object.Instantiate(skin.sharedMesh); mesh.name = skin.sharedMesh.name + " Damage UV";
                        if (!Unwrapping.GenerateSecondaryUVSet(mesh)) throw new Exception("UV2 unwrap failed: " + skin.name);
                        AssetDatabase.CreateAsset(mesh,meshPath);
                    }
                    managed.damageMesh = mesh; managed.useUv2 = true; renderers.Add(managed);
                    Debug.Log($"[EffectsValidation] Body mesh {skin.name}: {mesh.vertexCount} vertices, {mesh.subMeshCount} material slots, UV2 generated.");
                }
                var parts = new[] { BodyPart.Head,BodyPart.Body,BodyPart.LeftArm,BodyPart.RightArm,BodyPart.LeftLeg,BodyPart.RightLeg };
                var bones = new[] { HumanBodyBones.Head,HumanBodyBones.Chest,HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg };
                presenter.regions = new BodyDamageRegion[parts.Length];
                for (int i = 0; i < parts.Length; i++) presenter.regions[i] = new BodyDamageRegion { part = parts[i],anchor = animator.GetBoneTransform(bones[i]), radius = i == 1 ? .23f : .13f,renderers = renderers.ToArray() };
                PrefabUtility.SaveAsPrefabAsset(root,path);
                if (ShaderUtil.ShaderHasError(baker.shader) || ShaderUtil.ShaderHasError(surface.shader)) throw new Exception("Damage shader compile error");
                AssetDatabase.SaveAssets(); Debug.Log("[EffectsValidation] BodyDamage attached to existing Zombie prefab; original materials retained.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        static Material Material(string name, string shader)
        {
            var path = Root + "Materials/" + name + ".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(material,path); }
            return material;
        }
    }
}
