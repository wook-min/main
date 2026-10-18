using System;
using System.Collections.Generic;
using Battle;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkySeoul.CombatPresentation
{
    // Presentation-only pool owned by the BattleController's presentation subscriber.
    public sealed class ParryVfxPresenter : IDisposable
    {
        readonly CombatPresentationStyle style;
        readonly List<Slot> pool = new();
        GameObject poolPrefab;
        sealed class Slot { public GameObject instance; public IParryVisual visual; public IActor defender; public float until; }
        public ParryVfxPresenter(CombatPresentationStyle settings) { style = settings; }
        public void Tick()
        {
            foreach (var slot in pool)
                if (slot.instance != null && slot.instance.activeSelf && Time.unscaledTime >= slot.until) slot.instance.SetActive(false);
        }
        public void Present(DefenseEvent value)
        {
            if (value.Outcome != DefenseOutcome.Just && value.Outcome != DefenseOutcome.Guard && value.Outcome != DefenseOutcome.GuardBreak) return;
            Vector3 normal = (value.Defender as IGameObject)?.transform?.forward ?? Vector3.forward;
            if (value.Attacker is IGameObject a && a.transform != null && value.Defender is IGameObject d && d.transform != null)
                normal = a.transform.position - d.transform.position;
            var feedback = new ParryFeedback(value.Attacker, value.Defender, value.Point, normal, value.Stamina, value.MaximumStamina, value.Outcome, value.AttackInterrupted);
            Present(feedback, value.Outcome);
        }
        public void Present(ParryFeedback feedback, DefenseOutcome outcome = DefenseOutcome.Just)
        {
            if (style == null || style.parryEffectPrefab == null) return;
            if (poolPrefab != style.parryEffectPrefab)
            {
                Dispose(); poolPrefab = style.parryEffectPrefab;
            }
            pool.RemoveAll(slot => slot.instance == null);
            Slot available = null;
            foreach (var slot in pool)
                if (feedback.Defender != null && ReferenceEquals(slot.defender, feedback.Defender) && slot.instance.activeSelf) { available = slot; break; }
            if (available == null)
                foreach (var slot in pool) if (!slot.instance.activeSelf) { available = slot; break; }
            if (available == null && pool.Count < Mathf.Max(1, style.maxActiveEffects))
            {
                var go = Object.Instantiate(style.parryEffectPrefab);
                go.name = "Battle parry visual";
                var visual = go.GetComponent<IParryVisual>();
                if (visual == null)
                {
                    Debug.LogError("[CombatPresentation] Effect prefab needs IParryVisual on its root.", go);
                    Object.Destroy(go); return;
                }
                available = new Slot { instance = go, visual = visual }; pool.Add(available);
            }
            if (available == null) return;
            var instance = available.instance;
            if (!instance.activeSelf) instance.transform.SetPositionAndRotation(feedback.Position, Quaternion.LookRotation(feedback.Normal));
            float scale = style.effectScale;
            instance.transform.localScale = Vector3.one * scale; instance.SetActive(true);
            float duration = Mathf.Max(.05f, style.effectDuration * (outcome == DefenseOutcome.Guard ? .65f : 1));
            available.until = Time.unscaledTime + duration;
            available.defender = feedback.Defender;
            Color color = style.EvaluateDefense(outcome, feedback.Stamina, feedback.MaximumStamina);
            available.visual.Play(feedback, color, duration);
            if (style.parrySound != null && instance.TryGetComponent<AudioSource>(out var audio))
                audio.PlayOneShot(style.parrySound, style.soundVolume * (outcome == DefenseOutcome.Guard ? .6f : 1));
        }
        public void Dispose()
        {
            foreach (var slot in pool) if (slot.instance != null) Object.Destroy(slot.instance);
            pool.Clear();
        }
    }
}
