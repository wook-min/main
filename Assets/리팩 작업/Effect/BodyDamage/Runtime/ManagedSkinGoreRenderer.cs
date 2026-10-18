using UnityEngine;
using UnityEngine.Rendering;

namespace SkySeoul.Effects.BodyDamage
{
    // Lifecycle-safe SkinGore adapter. The unmodified upstream implementation is kept in ThirdParty.
    // Keeps its world-space AddDamage API, but replaces the delayed camera baker with a bounded command buffer.
    public sealed class ManagedSkinGoreRenderer : global::SkinGoreRenderer
    {
        public Material bakerMaterial;
        public Mesh damageMesh;
        public bool useUv2 = true;
        RenderTexture mask;
        Mesh baked;
        SkinnedMeshRenderer overlay;
        MaterialPropertyBlock properties;
        CommandBuffer commands;
        bool ready;
        public RenderTexture DamageMask => mask;

        #region Lifecycle
        void Start() => Prepare();
        void LateUpdate()
        {
            if (!ready || skin == null || overlay == null) return;
            overlay.enabled = skin.enabled;
            for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++) overlay.SetBlendShapeWeight(i,skin.GetBlendShapeWeight(i));
        }
        void OnEnable() { if (overlay != null) overlay.enabled = true; }
        void OnDisable() { if (overlay != null) overlay.enabled = false; }
        void OnDestroy()
        {
            commands?.Release();
            if (mask != null) { mask.Release(); Destroy(mask); }
            if (baked != null) Destroy(baked);
            if (overlay != null) Destroy(overlay.gameObject);
        }
        public bool Prepare()
        {
            if (ready) return true;
            if (skin == null || skin.sharedMesh == null || goreMaterial == null || bakerMaterial == null) return false;
            var source = damageMesh != null ? damageMesh : skin.sharedMesh;
            if (useUv2 && !source.HasVertexAttribute(VertexAttribute.TexCoord1))
            { Debug.LogWarning("[BodyDamage] Missing UV2: assign an unwrapped damage mesh; renderer skipped.",this); return false; }
            var go = new GameObject("Body damage surface"); go.layer = skin.gameObject.layer;
            go.transform.SetParent(skin.transform,false);
            overlay = go.AddComponent<SkinnedMeshRenderer>(); overlay.sharedMesh = source;
            overlay.bones = skin.bones; overlay.rootBone = skin.rootBone; overlay.localBounds = skin.localBounds;
            overlay.updateWhenOffscreen = true; overlay.shadowCastingMode = ShadowCastingMode.Off;
            var materials = new Material[source.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = goreMaterial;
            overlay.sharedMaterials = materials;
            int resolution = Mathf.Clamp(goreMapResolution,64,1024);
            mask = new RenderTexture(resolution,resolution,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear) { name = "Body damage mask", wrapMode = TextureWrapMode.Clamp };
            mask.Create(); baked = new Mesh { name = "Body damage posed mesh" };
            properties = new MaterialPropertyBlock(); commands = new CommandBuffer { name = "SkinGore UV damage" };
            ready = true; ResetDamage();
            properties.SetTexture("_GoreDamage",mask); properties.SetFloat("_UseUv2",useUv2 ? 1 : 0); overlay.SetPropertyBlock(properties);
            return true;
        }
        #endregion

        #region Damage
        public new void AddDamage(Vector3 position, float radius, float amount)
        {
            if (!Prepare() || radius <= 0 || amount <= 0) return;
            // Bake the matching overlay mesh so an independently unwrapped UV2 can retain all skin weights.
            overlay.BakeMesh(baked);
            properties.SetVector("_DamagePosition",position); properties.SetFloat("_DamageRadius",radius);
            properties.SetFloat("_DamageAmount",Mathf.Clamp01(amount));
            commands.Clear(); commands.SetRenderTarget(mask);
            for (int i = 0; i < baked.subMeshCount; i++) commands.DrawMesh(baked,overlay.transform.localToWorldMatrix,bakerMaterial,i,0,properties);
            Graphics.ExecuteCommandBuffer(commands);
        }
        public new void ResetDamage()
        {
            if (!ready) return;
            var previous = RenderTexture.active; RenderTexture.active = mask;
            GL.Clear(false,true,Color.clear); RenderTexture.active = previous;
        }
        #endregion
    }
}
