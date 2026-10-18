using System;
using Battle;
using SkySeoul.CombatPresentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkySeoul.Effects.ParryShield.Editor
{
    [InitializeOnLoad]
    public static class ParryShieldValidation
    {
        static ParryVfxPresenter presenter;
        static CombatPresentationStyle style;
        static int frame;
        static double deadline;
        static ParryShieldValidation() { EditorApplication.playModeStateChanged += State; }
        public static void Run()
        {
            SessionState.SetBool("Effects.ParryTest", true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
        static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool("Effects.ParryTest", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                frame = 0; deadline = EditorApplication.timeSinceStartup + 30;
                style = Object.Instantiate(Resources.Load<CombatPresentationStyle>("CombatPresentation/DefaultStyle"));
                style.maxActiveEffects = 2; presenter = new ParryVfxPresenter(style);
                EditorApplication.update += Tick;
            }
        }
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Parry test timeout");
                if (frame++ == 0)
                {
                    for (int n = 0; n < 8; n++) presenter.Present(new ParryFeedback(null,null,new Vector3(n*.05f,0,0),Vector3.forward,20,100,DefenseOutcome.Just,n == 0));
                    if (Object.FindObjectsByType<ParryShieldVisual>(FindObjectsSortMode.None).Length != 2) throw new Exception("Effect pool bound failed");
                }
                presenter.Tick();
                if (frame < 90) return;
                presenter.Dispose(); Object.Destroy(style);
                Debug.Log("[EffectsValidation] PASS Parry Play Mode: bounded pool, simultaneous playback, dispose.");
                Finish(0);
            }
            catch (Exception ex) { Debug.LogException(ex); Finish(1); }
        }
        static void Finish(int code)
        { EditorApplication.update -= Tick; SessionState.SetBool("Effects.ParryTest",false); EditorApplication.Exit(code); }
    }
}
