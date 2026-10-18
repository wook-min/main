using System;
using System.Collections.Generic;
using Battle;
using Character;
using UnityEngine;

namespace SkySeoul.Effects.BodyDamage
{
    [Serializable]
    public sealed class BodyDamageRegion
    {
        public BodyPart part;
        public Transform anchor;
        public Vector3 localOffset;
        [Min(.01f)] public float radius = .13f;
        public ManagedSkinGoreRenderer[] renderers;
    }

    [DisallowMultipleComponent]
    public sealed class BodyDamagePresenter : MonoBehaviour
    {
        public CharacterCombatComponent combat;
        public BodyDamageRegion[] regions = Array.Empty<BodyDamageRegion>();
        readonly Dictionary<Statistics,float> previous = new();
        sealed class Stamp { public BodyPart part; public float ratio; public Vector3? point; }
        readonly List<Stamp> pending = new();
        readonly HashSet<ManagedSkinGoreRenderer> surfaces = new();
        bool warned;

        #region Binding
        void OnEnable()
        {
            if (combat == null) combat = GetComponent<CharacterCombatComponent>();
            if (combat == null) { Debug.LogWarning("[BodyDamage] CharacterCombatComponent required.",this); return; }
            combat.Initialized += ResetVisuals; Bind();
        }
        void OnDisable()
        {
            if (combat != null) combat.Initialized -= ResetVisuals;
            foreach (var stat in previous.Keys) stat.OnValueChanged -= Changed;
            previous.Clear(); pending.Clear();
        }
        void Bind()
        {
            surfaces.Clear();
            foreach (var region in regions)
            {
                if (region == null) continue;
                if (region.renderers != null) foreach (var renderer in region.renderers) if (renderer != null) surfaces.Add(renderer);
                if (!((IDurability)combat).TryGetDurability(region.part,out var stat) || stat == null || previous.ContainsKey(stat)) continue;
                previous.Add(stat,stat.Value); stat.OnValueChanged += Changed;
            }
        }
        public void ResetVisuals()
        {
            foreach (var renderer in surfaces) if (renderer != null) renderer.ResetDamage();
            foreach (var stat in new List<Statistics>(previous.Keys)) previous[stat] = stat.Value;
            pending.Clear(); warned = false;
        }
        void Changed(Statistics stat)
        {
            float before = previous[stat]; previous[stat] = stat.Value;
            if (stat.Value >= before || stat.MaxValue <= 0) return;
            foreach (var region in regions)
                if (region != null && ((IDurability)combat).TryGetDurability(region.part,out var value) && ReferenceEquals(value,stat))
                {
                    if (!pending.Exists(p => p.part == region.part && Mathf.Approximately(p.ratio,stat.Value / stat.MaxValue)))
                        pending.Add(new Stamp { part = region.part, ratio = Mathf.Clamp01(stat.Value / stat.MaxValue) });
                }
        }
        // DefenseResolved occurs after Statistics changed, but before LateUpdate flushes the visual.
        public void RecordContact(BodyPart part, Vector3 worldPosition)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
                if (pending[i].part == part && !pending[i].point.HasValue) { pending[i].point = worldPosition; break; }
        }
        #endregion

        #region Presentation
        void LateUpdate()
        {
            if (pending.Count == 0) return;
            foreach (var stamp in pending)
            foreach (var region in regions)
            {
                if (region == null || stamp.part != region.part || region.renderers == null) continue;
                float ratio = stamp.ratio;
                Vector3 position = stamp.point.GetValueOrDefault();
                if (!stamp.point.HasValue)
                {
                    if (region.anchor == null) { Warn(); continue; }
                    position = region.anchor.TransformPoint(region.localOffset); Warn();
                }
                float stage = ratio <= 0 ? 1 : ratio <= .5f ? .68f : .3f;
                float radius = region.radius * (ratio <= 0 ? 1.6f : ratio <= .5f ? 1.3f : 1);
                foreach (var renderer in region.renderers) if (renderer != null) renderer.AddDamage(position,radius,stage);
            }
            pending.Clear();
        }
        void Warn()
        {
            if (warned) return; warned = true;
            Debug.LogWarning("[BodyDamage] No precise durability contact; using the mapped body-part anchor. Missing anchors are skipped. HP events are not treated as durability damage.",this);
        }
        #endregion
    }
}
