using System;
using Battle;
using GameUI;
using UnityEngine;
using UnityEngine.ResourceManagement;
using Unity.VisualScripting;

namespace SkySeoul.CombatPresentation
{
    public sealed class BattlePresentationController : IInitializable, IUpdateReceiver, IDisposable
    {
        BattleController battle;
        CombatPresentationStyle style;
        ParryVfxPresenter vfx;
        EnemyDurabilityWidget widget;
        UIHUD hud;
        IActor target;
        float nextHudCheck, lastContactAt;

        public void Bind(BattleController source)
        {
            battle = source;
            battle.OnCombatContact += OnContact;
            battle.OnDefenseResolved += OnDefense;
            battle.OnDead += OnDead;
        }
        public void Initialize()
        {
            style = Resources.Load<CombatPresentationStyle>("CombatPresentation/DefaultStyle");
            vfx = new ParryVfxPresenter(style); AttachHud();
        }
        public void Update(float unscaledDeltaTime)
        {
            vfx?.Tick();
            if (Time.unscaledTime >= nextHudCheck) { nextHudCheck = Time.unscaledTime + .5f; AttachHud(); }
            if (target != null && style != null && style.targetTimeout > 0 && Time.unscaledTime - lastContactAt >= style.targetTimeout) ClearTarget();
        }
        void AttachHud()
        {
            UIHUD current = UIController.Instance.MainHUD;
            if (current == null || widget != null && hud == current) return;
            hud = current; widget = hud.GetWidget<EnemyDurabilityWidget>();
            if (widget == null)
            {
                var prefab = Resources.Load<EnemyDurabilityWidget>("CombatPresentation/EnemyDurabilityWidget");
                if (prefab == null) return;
                widget = UnityEngine.Object.Instantiate(prefab, current.transform); widget.Configure(style);
                hud.AddWidget(widget);
            }
            if (target == null) widget.ClearTarget(); else widget.Bind(target);
        }
        void OnContact(IActor attacker, IActor defender, Vector3 point)
        {
            attacker = CombatPresentationUtility.Root(attacker); defender = CombatPresentationUtility.Root(defender);
            IActor next = attacker is IPlayable ? defender : defender is IPlayable ? attacker : null;
            if (next == null || next is IPlayable) return;
            lastContactAt = Time.unscaledTime;
            bool changed = !ReferenceEquals(next, target); target = next; AttachHud();
            if (widget != null && (changed || !ReferenceEquals(widget.TargetActor, next))) widget.Bind(next);
        }
        void OnDefense(DefenseEvent value)
        {
            vfx?.Present(value);
            if (value.Outcome == DefenseOutcome.Just && value.Attacker is IGameObject actor && actor.transform != null)
                actor.transform.GetComponent<SkySeoul.Effects.BodyDamage.BodyDamagePresenter>()?.RecordContact(value.Part, value.Point);
        }
        void OnDead(IActor actor) { if (ReferenceEquals(target, actor)) ClearTarget(); }
        void ClearTarget() { target = null; if (widget != null) widget.ClearTarget(); }
        public void Dispose()
        {
            if (battle != null)
            {
                battle.OnCombatContact -= OnContact; battle.OnDefenseResolved -= OnDefense; battle.OnDead -= OnDead;
            }
            battle = null; vfx?.Dispose(); vfx = null; ClearTarget();
        }
    }

    public static class CombatPresentationUtility
    {
        public static IActor Root(IActor actor)
        {
            for (int i = 0; i < 16 && actor is IOwn own && own.Owner != null && !ReferenceEquals(actor, own.Owner); i++) actor = own.Owner;
            return actor;
        }
    }
}
