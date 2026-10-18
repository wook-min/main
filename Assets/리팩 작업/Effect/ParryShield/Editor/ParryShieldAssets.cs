using System.IO;
using SkySeoul.CombatPresentation;
using UnityEditor;
using UnityEngine;

namespace SkySeoul.Effects.ParryShield.Editor
{
    public static class ParryShieldAssets
    {
        const string Root = "Assets/리팩 작업/Effect/ParryShield/";
        public static void Build()
        {
            Directory.CreateDirectory(Root + "Materials"); Directory.CreateDirectory(Root + "Prefabs");
            AssetDatabase.Refresh();
            var surfaceMaterial = Material("Surface", "SkySeoul/Effects/Parry Surface");
            var particleMaterial = Material("Sparks", "Universal Render Pipeline/Particles/Unlit");
            particleMaterial.SetFloat("_Surface", 1); particleMaterial.SetFloat("_Blend", 2);
            particleMaterial.SetFloat("_SrcBlend", 5); particleMaterial.SetFloat("_DstBlend", 1);
            particleMaterial.SetFloat("_ZWrite", 0); particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); particleMaterial.renderQueue = 3000;
            var surface = new GameObject("Shield Surface", typeof(MeshFilter), typeof(MeshRenderer));
            surface.GetComponent<MeshRenderer>().sharedMaterial = surfaceMaterial;
            surface.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.GetComponent<MeshRenderer>().receiveShadows = false;
            var surfacePrefab = PrefabUtility.SaveAsPrefabAsset(surface, Root + "Prefabs/ShieldSurface.prefab"); Object.DestroyImmediate(surface);
            var hit = Particle("Hit Flash", particleMaterial, 9, .18f, .035f, 1.4f);
            var shock = Particle("Interrupt Shockwave", particleMaterial, 32, .35f, .035f, 2.4f);
            var broken = Particle("Guard Break", particleMaterial, 18, .32f, .045f, 1.8f);
            var root = new GameObject("ParryShield", typeof(ParryShieldVisual), typeof(AudioSource));
            var visual = root.GetComponent<ParryShieldVisual>();
            visual.shieldSurface = surfacePrefab; visual.hitFlash = hit; visual.interruptShockwave = shock; visual.guardBreak = broken;
            var audio = root.GetComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 1;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/ParryShield.prefab"); Object.DestroyImmediate(root);
            var style = AssetDatabase.LoadAssetAtPath<CombatPresentationStyle>("Assets/리팩 작업/CombatPresentation/Resources/CombatPresentation/DefaultStyle.asset");
            style.parryEffectPrefab = prefab; style.effectScale = .85f;
            style.guardColor = new Color(.22f,.78f,1); style.justColor = new Color(.4f,.86f,1);
            EditorUtility.SetDirty(style); AssetDatabase.SaveAssets();
            if (UnityEditor.ShaderUtil.ShaderHasError(surfaceMaterial.shader)) throw new System.Exception("Parry surface shader errors.");
            Debug.Log("[EffectsValidation] Parry assets created and shader imported.");
        }
        static Material Material(string name, string shader)
        {
            string path = Root + "Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(material, path); }
            return material;
        }
        static ParticleSystem Particle(string name, Material material, short count, float life, float size, float speed)
        {
            var go = new GameObject(name, typeof(ParticleSystem)); var p = go.GetComponent<ParticleSystem>();
            var main = p.main; main.playOnAwake = false; main.loop = false; main.duration = .4f;
            main.startLifetime = life; main.startSize = size; main.startSpeed = speed; main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.useUnscaledTime = true;
            var emission = p.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0,count) });
            var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .025f;
            var alpha = p.colorOverLifetime; alpha.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1) },new[] { new GradientAlphaKey(1,0),new GradientAlphaKey(0,1) }); alpha.color = gradient;
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go,Root + "Prefabs/" + name + ".prefab"); Object.DestroyImmediate(go);
            return prefab.GetComponent<ParticleSystem>();
        }
    }
}
