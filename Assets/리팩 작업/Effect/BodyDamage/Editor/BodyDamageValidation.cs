using System;
using Battle;
using Character;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using BodyPart = Battle.BodyPart;

namespace SkySeoul.Effects.BodyDamage.Editor
{
    [InitializeOnLoad]
    public static class BodyDamageValidation
    {
        static GameObject actor;
        static CharacterCombatComponent combat;
        static BodyDamagePresenter presenter;
        static ManagedSkinGoreRenderer surface;
        static Statistics left, right;
        static Mesh mesh;
        static int frame;
        static BodyDamageValidation() { EditorApplication.playModeStateChanged += State; }
        public static void Run()
        {
            SessionState.SetBool("Effects.BodyTest",true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); EditorApplication.EnterPlaymode();
        }
        static void State(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Effects.BodyTest",false)) return;
            frame = 0; EditorApplication.update += Tick;
        }
        static void Tick()
        {
            try
            {
                frame++;
                if (frame == 1) Setup();
                if (frame == 10) { Check(0,0); left.Value = 75; presenter.RecordContact(BodyPart.LeftArm,new Vector3(-1,0,0)); }
                if (frame == 20) { Check(.3f,0); left.Value = 40; presenter.RecordContact(BodyPart.LeftArm,new Vector3(-1,0,0)); }
                if (frame == 30) { Check(.68f,0); left.Value = 0; presenter.RecordContact(BodyPart.LeftArm,new Vector3(-1,0,0)); }
                if (frame == 40) { Check(1,0); if (right.Value != 100) throw new Exception("Other durability changed"); combat.Initialize(); }
                if (frame == 50) { Check(0,0); Object.Destroy(actor); Object.Destroy(mesh); }
                if (frame == 60)
                {
                    if (surface != null) throw new Exception("Damage renderer leaked");
                    Debug.Log("[EffectsValidation] PASS Body Play Mode: GPU mask 100/75/40/0, independent left/right, initialization, reset, destruction."); Finish(0);
                }
            }
            catch (Exception ex) { Debug.LogException(ex); Finish(1); }
        }
        static void Setup()
        {
            actor = new GameObject("Damage test"); actor.SetActive(false);
            combat = actor.AddComponent<CharacterCombatComponent>();
            var serialized = new SerializedObject(combat); var list = serialized.FindProperty("durabilities"); list.arraySize = 2;
            for (int i = 0; i < 2; i++)
            { var item = list.GetArrayElementAtIndex(i); item.FindPropertyRelative("Part").intValue = (int)(i == 0 ? BodyPart.LeftArm : BodyPart.RightArm); item.FindPropertyRelative("Durability.maxValue").floatValue = 100; }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("Skin"); go.transform.SetParent(actor.transform,false);
            var skin = go.AddComponent<SkinnedMeshRenderer>();
            mesh = new Mesh { name = "Two part skin" };
            mesh.vertices = new[] {new Vector3(-1.5f,-.5f,0),new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(-1.5f,.5f,0),new Vector3(.5f,-.5f,0),new Vector3(1.5f,-.5f,0),new Vector3(1.5f,.5f,0),new Vector3(.5f,.5f,0)};
            mesh.uv2 = new[] {new Vector2(0,0),new Vector2(.5f,0),new Vector2(.5f,1),new Vector2(0,1),new Vector2(.5f,0),new Vector2(1,0),new Vector2(1,1),new Vector2(.5f,1)};
            mesh.uv = mesh.uv2; mesh.subMeshCount = 2; mesh.SetTriangles(new[]{0,2,1,0,3,2},0); mesh.SetTriangles(new[]{4,6,5,4,7,6},1);
            var weights = new BoneWeight[8]; for (int i=0;i<8;i++) weights[i] = new BoneWeight {boneIndex0=0,weight0=1};
            mesh.boneWeights=weights; mesh.bindposes=new[]{Matrix4x4.identity}; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            skin.sharedMesh=mesh; skin.bones=new[]{actor.transform}; skin.rootBone=actor.transform;
            surface=go.AddComponent<ManagedSkinGoreRenderer>(); surface.skin=skin; surface.goreMapResolution=128;
            surface.bakerMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/리팩 작업/Effect/BodyDamage/Materials/Baker.mat");
            surface.goreMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/리팩 작업/Effect/BodyDamage/Materials/Surface.mat");
            skin.sharedMaterials=new[]{surface.goreMaterial,surface.goreMaterial};
            presenter=actor.AddComponent<BodyDamagePresenter>(); presenter.combat=combat;
            presenter.regions=new[]{ new BodyDamageRegion {part=BodyPart.LeftArm,anchor=actor.transform,radius=.3f,renderers=new[]{surface}}, new BodyDamageRegion {part=BodyPart.RightArm,anchor=actor.transform,radius=.3f,renderers=new[]{surface}} };
            actor.SetActive(true); combat.Initialize();
            ((IDurability)combat).TryGetDurability(BodyPart.LeftArm,out left); ((IDurability)combat).TryGetDurability(BodyPart.RightArm,out right);
            if (!surface.Prepare()) throw new Exception("Surface initialization failed");
        }
        static void Check(float expectedLeft,float expectedRight)
        {
            var old=RenderTexture.active; RenderTexture.active=surface.DamageMask;
            var tex=new Texture2D(128,128,TextureFormat.RGBA32,false,true); tex.ReadPixels(new Rect(0,0,128,128),0,0); tex.Apply(); RenderTexture.active=old;
            float l=tex.GetPixel(32,64).r,r=tex.GetPixel(96,64).r; Object.Destroy(tex);
            if (Mathf.Abs(l-expectedLeft)>.03f || Mathf.Abs(r-expectedRight)>.03f) throw new Exception($"Damage mask expected {expectedLeft}/{expectedRight}, actual {l}/{r}");
        }
        static void Finish(int code) { EditorApplication.update-=Tick; SessionState.SetBool("Effects.BodyTest",false); EditorApplication.Exit(code); }
    }
}
