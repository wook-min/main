using System;
using System.IO;
using Battle;
using SkySeoul.CombatPresentation;
using SkySeoul.Effects.ParryShield;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using BodyPart = Battle.BodyPart;

namespace SkySeoul.Effects.DurabilityHUD.Editor
{
    [InitializeOnLoad]
    public static class DurabilityHudValidation
    {
        static EnemyDurabilityWidget widget;
        static EffectsValidationActor actor,other;
        static Statistics left;
        static Camera camera;
        static RenderTexture output;
        static ParryVfxPresenter vfx;
        static int frame;
        static DurabilityHudValidation() { EditorApplication.playModeStateChanged += State; }
        public static void Run()
        {
            SessionState.SetBool("Effects.HudTest",true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); EditorApplication.EnterPlaymode();
        }
        static void State(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Effects.HudTest",false)) return;
            frame=0; EditorApplication.update+=Tick;
        }
        static void Tick()
        {
            try
            {
                frame++;
                if (frame==1) Setup();
                if (frame==10) { Check(1); Capture("hud-100"); left.Value=50; }
                if (frame==20) { Check(.5f); Capture("hud-left-50"); left.Value=0; }
                if (frame==30) { Check(0); Capture("hud-left-0"); widget.Bind(other); left.Value=100; }
                if (frame==40) { Check(1); widget.ClearTarget(); if(widget.GetComponent<CanvasGroup>().alpha!=0) throw new Exception("Clear did not hide HUD"); widget.Bind(actor); actor.HP.Value=0; }
                if (frame==50) { if(widget.TargetActor!=null) throw new Exception("Dead target retained"); actor.HP.Initialize(); widget.Bind(actor); widget.gameObject.SetActive(false); left.Value=40; widget.gameObject.SetActive(true); }
                if (frame==60) { Check(.4f); actor.gameObject.SetActive(false); }
                if (frame==70)
                {
                    if(widget.TargetActor!=null) throw new Exception("Disabled target retained");
                    vfx.Dispose(); output.Release(); Object.Destroy(output);
                    Debug.Log("[EffectsValidation] PASS HUD Play Mode: 78 cells, exact 50% threshold, 0%, independent parts, target switch/death/disable/re-enable, same-defender shield coalescing."); Finish(0);
                }
            }
            catch(Exception ex) { Debug.LogException(ex); Finish(1); }
        }
        static void Setup()
        {
            camera=new GameObject("Preview camera",typeof(Camera)).GetComponent<Camera>();
            camera.transform.position=new Vector3(0,1,-5); camera.backgroundColor=new Color(.025f,.045f,.065f); camera.clearFlags=CameraClearFlags.SolidColor;
            output=new RenderTexture(1920,1080,24); output.Create(); camera.targetTexture=output;
            var canvas=new GameObject("HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080);
            var prefab=Resources.Load<EnemyDurabilityWidget>("CombatPresentation/EnemyDurabilityWidget");
            widget=Object.Instantiate(prefab,canvas.transform);
            var style=Resources.Load<CombatPresentationStyle>("CombatPresentation/DefaultStyle"); widget.Configure(style);
            actor=new EffectsValidationActor("First target"); other=new EffectsValidationActor("Second target");
            actor.TryGetDurability(BodyPart.LeftArm,out left); widget.Bind(actor);
            vfx=new ParryVfxPresenter(style);
            for(int i=0;i<6;i++) vfx.Present(new ParryFeedback(null,actor,new Vector3(i*.05f,1.2f,.9f),Vector3.forward,30,100));
            if(Object.FindObjectsByType<ParryShieldVisual>(FindObjectsSortMode.None).Length!=1) throw new Exception("Duplicate defender shield");
        }
        static void Check(float ratio)
        {
            var graphics=widget.GetComponentsInChildren<DurabilitySegmentsGraphic>();
            int count=0;
            foreach(var graphic in graphics)
            {
                count+=graphic.SegmentCount;
                bool isLeft=graphic.name.StartsWith("LeftArm"); float r=isLeft?ratio:1;
                if(graphic.LitCount!=Mathf.CeilToInt(graphic.SegmentCount*r)) throw new Exception("Wrong cell count: "+graphic.name);
                if(isLeft && r==.5f && graphic.color.b>.5f) throw new Exception("50% must be yellow");
                if(isLeft && r==0 && graphic.color.r<.9f) throw new Exception("Zero must have red borders");
            }
            if(count!=78) throw new Exception("Traced cells missing");
            if(widget.GetComponentsInChildren<Text>().Length!=0) throw new Exception("Numeric labels remain");
        }
        static void Capture(string name)
        {
            Canvas.ForceUpdateCanvases(); camera.Render(); var old=RenderTexture.active; RenderTexture.active=output;
            var texture=new Texture2D(output.width,output.height,TextureFormat.RGB24,false); texture.ReadPixels(new Rect(0,0,output.width,output.height),0,0);texture.Apply();
            Directory.CreateDirectory("Documentation/Effects/Previews"); File.WriteAllBytes("Documentation/Effects/Previews/"+name+".png",texture.EncodeToPNG());
            RenderTexture.active=old; Object.Destroy(texture);
        }
        static void Finish(int code) { EditorApplication.update-=Tick; SessionState.SetBool("Effects.HudTest",false); EditorApplication.Exit(code); }
    }
}
